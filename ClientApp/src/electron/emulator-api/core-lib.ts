import { app } from 'electron'
import { join } from 'node:path'
import { existsSync } from 'node:fs'
import koffi from 'koffi'

function nativeBinaryPath() {
  const libraryNames: Partial<Record<NodeJS.Platform, string>> = {
    win32: 'NNNES.Emulator.Core.dll',
    darwin: 'libNNNES.Emulator.Core.dylib',
    linux: 'libNNNES.Emulator.Core.so',
  }
  const libraryName = libraryNames[process.platform]

  if (!libraryName) {
    throw new Error(`Unsupported platform for the native emulator library: ${process.platform}`)
  }

  const nativeDirectory = app.isPackaged
    ? join(process.resourcesPath, 'native')
    : join(app.getAppPath(), 'native')

  return join(nativeDirectory, libraryName)
}

const binaryPath = nativeBinaryPath()
if (!existsSync(binaryPath)) {
  throw new Error(`Native emulator shared library not found for ${process.platform}: ${binaryPath}`)
}

const nativeLibrary = koffi.load(binaryPath)

export default nativeLibrary
