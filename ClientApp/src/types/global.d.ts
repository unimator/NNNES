import { CreateSessionOptions, Session } from "../electron/emulator/session"

declare global {
    interface Window {
        emulator: {
            pickRom(): Promise<string | null>
            pickSessionDestination(): Promise<string | null>
            loadSession(): Promise<Session | null>
            unloadSession(): Promise<void>
            playSession(session: Session): Promise<void>
            createSession(options: CreateSessionOptions): Promise<Session>
            onSessionChanged(callback: (session: Session | null) => void): () => void
            stop(): Promise<void>
            setControllerState(state: number): void
            onFrame(callback: (frame: ArrayBuffer) => void): () => void
        }
    }
}
export {};
