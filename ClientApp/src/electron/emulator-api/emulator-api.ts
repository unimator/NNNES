import nativeLibrary from "./core-lib.ts"

type EmulatorApi = {
  CreateInstance(): bigint
  DestroyInstance(nes: bigint): void
  ResetState(nes: bigint): void
  SetCartridge(nes: bigint, cartridge: bigint): void
  SetControllerState(nes: bigint, controller: number, state: number): void
  SetFrameBuffer(nes: bigint, buffer: bigint): void
  SetControllerState(nes: bigint, controller: number, state: number): void
  Clock(nes: bigint): void
  GetFrameHandle(nes: bigint): bigint
  IsFrameReady(nes: bigint): boolean
  NextFrame(nes: bigint): void
}

const emulatorApi = {
    CreateInstance: nativeLibrary.func('uintptr_t CreateInstance()') as () => bigint,
    DestroyInstance: nativeLibrary.func('void DestroyInstance(uintptr_t nes)') as (nes: bigint) => void,
    ResetState: nativeLibrary.func('void ResetState(uintptr_t nes)') as (nes: bigint) => void,
    SetCartridge: nativeLibrary.func('void SetCartridge(uintptr_t nes, uintptr_t cartridge)') as (nes: bigint, cartridge: bigint) => void,
    SetFrameBuffer: nativeLibrary.func('void SetFrameBuffer(uintptr_t nes, uint32_t *buffer)') as (nes: bigint, buffer: bigint) => void,
    SetControllerState: nativeLibrary.func('void SetControllerState(uintptr_t nes, uint8_t controller, uint8_t state)') as (nes: bigint, controller: number, state: number) => void,
    Clock: nativeLibrary.func('void Clock(uintptr_t nes)') as (nes: bigint) => void,
    GetFrameHandle: nativeLibrary.func('uintptr_t GetFrameHandle(uintptr_t nes) ') as (nes: bigint) => bigint,
    IsFrameReady: nativeLibrary.func('bool IsFrameReady(uintptr_t nes) ') as (nes: bigint) => boolean,
    NextFrame: nativeLibrary.func('void NextFrame(uintptr_t nes) ') as (nes: bigint) => void
} as EmulatorApi

export default emulatorApi
