from contextlib import contextmanager
import socket
from collections.abc import Generator

from .protocol import DEFAULT_PORT, EmulatorConnection

@contextmanager
def accept_emulators(ports: list[int] = [DEFAULT_PORT]) ->  Generator[list[EmulatorConnection], None, None]:
    emulator_connections : list[EmulatorConnection] = []
    listeners : list[socket.socket] = []
    try:
        for port in ports:
            listener = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
            listener.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
            listener.bind(("0.0.0.0", port))
            listener.listen(1)

            listeners.append(listener)

            print(f"Waiting for Windows emulator at localhost:{port} ...", flush=True)

            connection, address = listener.accept()
            
            print(f"Emulator connected from {address[0]}.", flush=True)

            emulator_connection = EmulatorConnection(connection)
            emulator_connection.handshake()

            print(f"Connected to emulator on port {port}")

            emulator_connections.append(emulator_connection)
        yield emulator_connections
    finally:
        for connection in emulator_connections:
            try:
                connection.socket.close()
            except:
                print(f"Failed to close connection {connection.socket}")

        for listener in listeners:
            try:
                listener.close()
            except:
                print(f"Failed to close listener {listener}")