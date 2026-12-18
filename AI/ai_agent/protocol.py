import socket
import struct

from dataclasses import dataclass

from . import messages

DEFAULT_PORT = 8765

class ProtocolError(RuntimeError):
    pass

@dataclass(frozen=True)
class GameObservation:
    screen_calls: tuple[int, ...]
    success: bool
    failure: bool
    score: int

class EmulatorConnection:
    def __init__(self, socket: socket.socket):
        self.socket = socket

    def _read_exact(self, size: int) -> bytes:
        result = bytearray()
        while len(result) < size:
            chunk = self.socket.recv(size - len(result))
            if not chunk:
                raise ConnectionError("The emulator has closed connection.")
            result.extend(chunk)
        return bytes(result)

    def _read_message(self) -> bytes:
        (length,) = struct.unpack("<I", self._read_exact(4))
        if length < 1 or length > 1_000_000:
            raise ProtocolError(f"Invalid message length: {length}")
        return self._read_exact(length)

    def _write_message(self, payload: bytes) -> None:
        self.socket.sendall(struct.pack("<I", len(payload)) + payload)

    def _request(self, command: bytes) -> GameObservation:
        self._write_message(command)

    def handshake(self) -> None:
        payload = self._read_message()
        if len(payload) != 2 or payload[0] != messages.HELLO:
            raise ProtocolError("The emulator sent an invalid hello message.")
        if payload[1] != messages.PROTOCOL_VERSION:
                raise ProtocolError(f"Unsupported protocol version {payload[1]}.")

    def reset(self) -> GameObservation:
        return self._request(messages.RESET_COMMAND)
        
    def shutdown_host(self) -> None:
        try:
            self._write_message(messages.SHUTDOWN_COMMAND)
        except OSError:
            pass

