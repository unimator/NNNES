import { useState } from 'react'
import Screen from './Screen'
import type { Session } from '../../electron/emulator/session'

interface CurrentSessionProps {
    session: Session
}

export const CurrentSession = ({ session }: CurrentSessionProps) => {
    const [isPlaying, setIsPlaying] = useState(false)
    const [error, setError] = useState<string | null>(null)

    const play = async () => {
        try {
            setError(null)
            await window.emulator.playSession(session)
            setIsPlaying(true)
        } catch (reason) {
            setError(reason instanceof Error ? reason.message : 'Could not start emulation.')
        }
    }

    if (isPlaying) return <Screen onClose={() => { void window.emulator.stop(); setIsPlaying(false) }} />

    return <section className="flex w-[min(520px,calc(100vw-32px))] flex-col gap-3 rounded-lg border border-[#30303a] bg-[#1b1b22] p-6">
        <h1 className="m-0 text-xl font-semibold">Current Session</h1>
        <p className="m-0 text-[#b8b8c2]">Session name: <strong className="font-medium text-white">{session.name}</strong></p>
        <button type="button" onClick={() => { void play() }} className="cursor-pointer self-start rounded-[4px] border-0 bg-[#4646cb] px-6 py-3 text-white hover:bg-[#5858e0]">Play</button>
        {error && <p role="alert" className="m-0 text-sm text-[#ff9999]">{error}</p>}
    </section>
}
