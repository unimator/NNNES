import { contextBridge, ipcRenderer } from 'electron'
import { CreateSessionOptions, Session } from './emulator/session.ts'

contextBridge.exposeInMainWorld('emulator', {
  pickRom: () => ipcRenderer.invoke('emulator:pick-rom') as Promise<string | null>,
  pickSessionDestination: () => ipcRenderer.invoke('emulator:pick-session-destination') as Promise<string | null>,
  loadSession: () => ipcRenderer.invoke('emulator:load-session') as Promise<Session | null>,
  unloadSession: () => ipcRenderer.invoke('emulator:unload-session') as Promise<void>,
  playSession: (session: Session) => ipcRenderer.invoke('emulator:play-session', session) as Promise<void>,
  stop: () => ipcRenderer.invoke('emulator:stop') as Promise<void>,
  setControllerState: (state: number) => ipcRenderer.send('emulator:controller-state', state),
  createSession: (options: CreateSessionOptions) => ipcRenderer.invoke('emulator:create-session', options) as Promise<Session>,
  onSessionChanged: (callback: (session: Session | null) => void) => {
    const listener = (_event: unknown, session: Session | null) => callback(session)
    ipcRenderer.on('session:changed', listener)
    return () => ipcRenderer.removeListener('session:changed', listener)
  },
  onFrame: (callback: (frame: ArrayBuffer) => void) => {
    const listener = (_event: unknown, frame: ArrayBuffer) => callback(frame)
    ipcRenderer.on('emulator:frame', listener)
    return () => ipcRenderer.removeListener('emulator:frame', listener)
  },
})
