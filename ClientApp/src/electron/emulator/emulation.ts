import { ipcMain } from "electron"
import { readFile } from "node:fs/promises"
import { createRequire } from "node:module"
import cartridgeApi from "../emulator-api/cartridge-api.ts"
import emulatorApi from "../emulator-api/emulator-api.ts"
import { Session } from "./session.ts";

const require = createRequire(import.meta.url)
const FRAME_BYTES = 256 * 240 * 4
const FRAME_INTERVAL_MS = 1000 / 60

interface Emulation { 
    session: Session | null,
    nesInstance: bigint | undefined,
    sender: Electron.WebContents,
    frameTimer: NodeJS.Timeout | undefined
}

let emulation: Emulation | null = null;

function stopEmulator() {
  if (!emulation) return
  const active = emulation
  emulation = null
  if (active.frameTimer) clearInterval(active.frameTimer)
  if (active.nesInstance !== undefined) emulatorApi.DestroyInstance(active.nesInstance)
}

function startEmulator(session: Session, romBytes: Buffer, sender: Electron.WebContents) {
  stopEmulator()
  const ffi = require('koffi')
  const nesInstance = emulatorApi.CreateInstance()
  const cartridge = cartridgeApi.LoadINes(romBytes, romBytes.byteLength)
  if (cartridge === 0n) {
    emulatorApi.DestroyInstance(nesInstance)
    throw new Error('Could not load the session ROM.')
  }
  emulatorApi.SetCartridge(nesInstance, cartridge)
  emulatorApi.ResetState(nesInstance)
  emulation = { session, nesInstance, sender, frameTimer: undefined }

  emulation.frameTimer = setInterval(() => {
    if (!emulation || emulation.nesInstance === undefined) return
    emulatorApi.NextFrame(nesInstance)
    const source = emulatorApi.GetFrameHandle(nesInstance)
    const pixels = ffi.decode(source, 'uint32_t', FRAME_BYTES / 4) as number[]
    const frame = Buffer.allocUnsafe(FRAME_BYTES)
    for (let i = 0; i < pixels.length; i++) frame.writeUInt32LE(pixels[i], i * 4)
    const arrayBuffer = frame.buffer.slice(frame.byteOffset, frame.byteOffset + FRAME_BYTES)
    if (!sender.isDestroyed()) sender.send('emulator:frame', arrayBuffer)
  }, FRAME_INTERVAL_MS)
}

export default function registerEmulationHandlers() {
  ipcMain.handle('emulator:play-session', async (event, session: Session) => {
    if (!session?.id) throw new Error('No session is selected.')
    const data = await readFile(session.id)
    const headerSize = 12
    if (data.byteLength < headerSize || data.toString('ascii', 0, 4) !== 'NNN1') throw new Error('Invalid session file header.')
    const metadataLength = data.readUInt32LE(4)
    const romLength = data.readUInt32LE(8)
    const romStart = headerSize + metadataLength
    if (romStart + romLength !== data.byteLength) throw new Error('Session file is truncated or contains unexpected data.')
    startEmulator(session, data.subarray(romStart, romStart + romLength), event.sender)
  })
  ipcMain.handle('emulator:stop', () => stopEmulator())
  ipcMain.on('emulator:controller-state', (event, state: number) => {
    if (emulation && event.sender === emulation.sender) {
      emulatorApi.SetControllerState(emulation.nesInstance!, 0, state & 0xff)
    }
  })
}
