from __future__ import annotations

import socket
from collections.abc import Iterator
from contextlib import contextmanager

from .profile import require_supported_rom
from .protocol import DEFAULT_PORT, EmulatorConnection, write_message


@contextmanager
def accept_emulator(port: int = DEFAULT_PORT) -> Iterator[EmulatorConnection]:
    """Listen in WSL for the Windows emulator's localhost-forwarded connection."""
    listener = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    listener.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    listener.bind(("0.0.0.0", port))
    listener.listen(1)
    print(f"Waiting for Windows emulator at localhost:{port} ...", flush=True)
    try:
        connection, address = listener.accept()
        print(f"Emulator connected from {address[0]}.", flush=True)
        with connection:
            emulator = EmulatorConnection(connection)
            emulator.handshake()
            try:
                require_supported_rom(emulator.rom_sha1)
            except ValueError as exc:
                write_message(connection, b"\xFF" + str(exc).encode("utf-8"))
                raise
            print(f"Using supported SMB1 ROM ({emulator.rom_sha1}).", flush=True)
            yield emulator
    finally:
        listener.close()
