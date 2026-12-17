from __future__ import annotations

import socket
import struct
import threading
from concurrent.futures import Future
from dataclasses import dataclass

PROTOCOL_VERSION = 3
DEFAULT_PORT = 8765
FRAME_CELLS = 32 * 30
OBSERVATION_TYPE = 0x81
ERROR_TYPE = 0xFF


class ProtocolError(RuntimeError):
    pass


@dataclass(frozen=True)
class GameObservation:
    cells: tuple[int, ...]
    world: int
    level: int
    player_page: int
    player_x: int
    lives: int
    oper_mode: int
    terminal: bool
    level_cleared: bool
    died: bool
    deaths: int


def _read_exact(sock: socket.socket, size: int) -> bytes:
    result = bytearray()
    while len(result) < size:
        chunk = sock.recv(size - len(result))
        if not chunk:
            raise ConnectionError("The emulator host closed the connection.")
        result.extend(chunk)
    return bytes(result)


def read_message(sock: socket.socket) -> bytes:
    (length,) = struct.unpack("<I", _read_exact(sock, 4))
    if length < 1 or length > 1_000_000:
        raise ProtocolError(f"Invalid message length: {length}")
    return _read_exact(sock, length)


def write_message(sock: socket.socket, payload: bytes) -> None:
    sock.sendall(struct.pack("<I", len(payload)) + payload)


class EmulatorConnection:
    """Synchronous RPC client over the full-duplex Windows-to-WSL socket."""

    def __init__(self, sock: socket.socket):
        self.sock = sock
        self.rom_sha1 = ""
        self.host_mode = "headless"
        self._write_lock = threading.Lock()
        self._pending_lock = threading.Lock()
        self._pending: dict[int, Future[GameObservation]] = {}
        self._next_request_id = 1
        self._reader = threading.Thread(target=self._read_responses, daemon=True)
        self._reader.start()

    def handshake(self) -> None:
        payload = read_message(self.sock)
        if len(payload) != 23 or payload[0] != 0x01:
            raise ProtocolError("The emulator sent an invalid hello message.")
        if payload[1] != PROTOCOL_VERSION:
            raise ProtocolError(f"Unsupported protocol version {payload[1]}.")
        self.host_mode = "winforms" if payload[2] else "headless"
        self.rom_sha1 = payload[3:].hex()

    def reset(self, episode_id: int = 0) -> GameObservation:
        return self._request(b"\x10" + struct.pack("<I", episode_id))

    def step(self, button_mask: int, frames: int = 4, episode_id: int = 0) -> GameObservation:
        if button_mask & ~0xF3:
            raise ValueError("Button mask may only contain A, B, Up, Down, Left, and Right.")
        if not 1 <= frames <= 120:
            raise ValueError("The action frame count must be between 1 and 120.")
        return self._request(b"\x11" + struct.pack("<I", episode_id) + bytes([button_mask]) + struct.pack("<H", frames))

    def shutdown_host(self) -> None:
        try:
            write_message(self.sock, b"\x12")
        except OSError:
            pass

    def _request(self, command: bytes) -> GameObservation:
        with self._pending_lock:
            request_id = self._next_request_id
            self._next_request_id += 1
            future: Future[GameObservation] = Future()
            self._pending[request_id] = future
        try:
            with self._write_lock:
                write_message(self.sock, command + struct.pack("<I", request_id))
            return future.result()
        finally:
            with self._pending_lock:
                self._pending.pop(request_id, None)

    def _read_responses(self) -> None:
        try:
            while True:
                payload = read_message(self.sock)
                if payload[0] == ERROR_TYPE:
                    raise ProtocolError(payload[1:].decode("utf-8", errors="replace"))
                if len(payload) < 5:
                    raise ProtocolError("Response is missing its request ID.")
                (request_id,) = struct.unpack("<I", payload[1:5])
                observation = self._parse_observation(payload[5:])
                with self._pending_lock:
                    future = self._pending.get(request_id)
                if future is None:
                    raise ProtocolError(f"Unexpected response ID {request_id}.")
                future.set_result(observation)
        except BaseException as exc:
            with self._pending_lock:
                pending = list(self._pending.values())
            for future in pending:
                if not future.done():
                    future.set_exception(exc)

    def _read_observation(self) -> GameObservation:
        return self._parse_observation(read_message(self.sock))

    def _parse_observation(self, payload: bytes) -> GameObservation:
        if payload[0] == ERROR_TYPE:
            raise ProtocolError(payload[1:].decode("utf-8", errors="replace"))
        expected_length = 5 + FRAME_CELLS * 2 + 11
        if payload[0] != OBSERVATION_TYPE or len(payload) != expected_length:
            raise ProtocolError(f"Invalid observation payload (type={payload[0]:#x}, size={len(payload)}).")

        cell_data_end = 5 + FRAME_CELLS * 2
        cells = struct.unpack(f"<{FRAME_CELLS}H", payload[5:cell_data_end])
        if any(cell > 0x13F for cell in cells):
            raise ProtocolError("CompactFrame contains a category outside the supported range 0..319.")
        state_end = cell_data_end + 9
        world, level, player_page, player_x, lives, oper_mode, terminal, cleared, died = payload[cell_data_end:state_end]
        (deaths,) = struct.unpack("<H", payload[state_end:state_end + 2])
        return GameObservation(
            cells=cells,
            world=world,
            level=level,
            player_page=player_page,
            player_x=player_x,
            lives=lives,
            oper_mode=oper_mode,
            terminal=bool(terminal),
            level_cleared=bool(cleared),
            died=bool(died),
            deaths=deaths,
        )
