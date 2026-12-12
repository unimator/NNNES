import { useState } from 'react'
import { CreateSessionForm } from './components/CreateSessionForm'
import { CurrentSession } from './components/CurrentSession'
import type { Session } from '../electron/emulator/session'

export const App = () => {
    const [showCreateSession, setShowCreateSession] = useState(false)
    const [currentSession, setCurrentSession] = useState<Session | null>(null)
    const [loadError, setLoadError] = useState<string | null>(null)

    const loadSession = async () => {
        try {
            setLoadError(null)
            const session = await window.emulator.loadSession()
            if (session) setCurrentSession(session)
        } catch (error) {
            setLoadError(error instanceof Error ? error.message : 'Could not load session file.')
        }
    }

    const unloadSession = async () => {
        await window.emulator.stop()
        await window.emulator.unloadSession()
        setCurrentSession(null)
        setShowCreateSession(false)
    }

    return <main className="grid min-h-screen grid-rows-[52px_1fr_32px]">
        <header className="flex items-center justify-between border-b border-[#30303a] bg-[#1b1b22] px-4">
            <strong className="tracking-[.08em]">NNNES</strong>
            {currentSession && <button type="button" onClick={unloadSession} className="cursor-pointer rounded border-0 bg-transparent px-3 py-1 text-[#b8b8c2] hover:text-white">Go back</button>}
        </header>
        <main className="flex items-center justify-center">
            {currentSession ? <CurrentSession session={currentSession} /> : showCreateSession ? <CreateSessionForm onCancel={() => setShowCreateSession(false)} onCreated={setCurrentSession} /> : <div className="flex gap-4">
                <button onClick={() => setShowCreateSession(true)} className="cursor-pointer rounded-[4px] border-0 bg-[#4646cb] px-6 py-3 text-white hover:bg-[#5858e0]">
                    Create Session
                </button>
                <button onClick={loadSession} className="cursor-pointer rounded-[4px] border-0 bg-[#4646cb] px-6 py-3 text-white hover:bg-[#5858e0]">
                    Load Session
                </button>
                {loadError && <p role="alert" className="absolute mt-16 text-sm text-[#ff9999]">{loadError}</p>}
            </div>}
        </main>
    </main>
}
