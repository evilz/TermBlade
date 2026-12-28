"""Run a Release Razor sample on a real PTY. Usage: python tests/check-terminal.py [sample [args...]]"""
import os
import re
import subprocess
import sys
import threading
import time

args = sys.argv[1:] or ["keypress"]
command = ["dotnet", "samples/TermBlade.Razor.Samples/bin/Release/net10.0/TermBlade.Razor.Samples.dll", *args]
windows = os.name == "nt"
if windows:
    from winpty import PtyProcess
    child = PtyProcess.spawn(command, dimensions=(40, 120))
    send = child.write
    receive = child.read
    alive = child.isalive
else:
    import pyte
    import fcntl
    import pty
    import select
    import struct
    import termios
    master, slave = pty.openpty()
    fcntl.ioctl(slave, termios.TIOCSWINSZ, struct.pack("HHHH", 40, 120, 0, 0))
    before = termios.tcgetattr(slave)
    child = subprocess.Popen(command, stdin=slave, stdout=slave, stderr=slave)
    send = lambda s: os.write(master, s.encode())
    receive = lambda: os.read(master, 8192)
    alive = lambda: child.poll() is None

chunks = []


def drain():
    try:
        while chunk := receive():
            chunks.append(chunk)
    except (OSError, EOFError):
        pass


def wait_for(predicate):
    until = time.monotonic() + 25
    while not predicate():
        if time.monotonic() > until:
            if args[0] in ("keypress", "editor"):
                print(screen())
            raise TimeoutError(f"Terminal did not respond for {args[0]} ({len(chunks)} chunks)")
        time.sleep(0.05)


def screen():
    if not windows:
        # A diff skips unchanged letters. Inspect the terminal cells, not the byte stream.
        current = pyte.Screen(120, 40)
        pyte.Stream(current).feed(b"".join(chunks).decode(errors="replace"))
        return "\n".join(current.display)
    return re.sub(r"\x1b\[[0-9;?]*[a-zA-Z]", "", "".join(chunks))


threading.Thread(target=drain, daemon=True).start()
try:
    expected = {"keypress": "Waiting for input", "chess": "White:", "openapi": "OpenAPI", "github": "GitHub /",
                "editor": "Razor Editor"}[args[0]]
    wait_for(lambda: expected in screen())
    if args[0] == "keypress":
        send("x")
        wait_for(lambda: "Last key" in screen() or "char: x" in screen())
    if args[0] == "editor" and not windows:
        send("\x1b[1;5C")
        time.sleep(0.2)
        send("!")
        wait_for(lambda: "! is an" in screen())
    send("q")
    wait_for(lambda: not alive())
    assert child.wait() == 0
    if not windows:
        # Darwin sets PENDIN when restoring ICANON. Exercise the next canonical
        # read so the kernel processes pending input before comparing every flag.
        if sys.platform == "darwin" and before[3] & termios.ICANON:
            send("ok\n")
            assert select.select([slave], [], [], 5)[0], "canonical input did not resume"
            assert os.read(slave, 3) == b"ok\n", "unexpected pending input"
        after = termios.tcgetattr(slave)
        changes = {name: (original, current) for name, original, current in zip(
            ("iflag", "oflag", "cflag", "lflag", "ispeed", "ospeed", "cc"), before, after)
            if original != current}
        assert not changes, f"terminal attributes leaked: {changes}"
        wait_for(lambda: b"\x1b[?1049l" in b"".join(chunks))
    print("Terminal check passed for", args[0])
finally:
    if alive():
        child.terminate()
    if windows:
        child.close()
    else:
        os.close(slave)
        os.close(master)
