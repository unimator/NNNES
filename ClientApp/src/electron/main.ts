import { app, BrowserWindow, ipcMain, dialog } from 'electron'
import createMainWindow from './windows/main-window.ts'
import registerSessionHandlers from './emulator/session.ts'
import registerEmulationHandlers from './emulator/emulation.ts'

let mainWindow: BrowserWindow | null = null



app.whenReady().then(() => {
  registerSessionHandlers();
  registerEmulationHandlers();
  mainWindow = createMainWindow();

  app.on('activate', () => {
    if (BrowserWindow.getAllWindows().length === 0) createMainWindow()
  })

   mainWindow.on('closed', () => {
    mainWindow = null
  })

})

app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit()
})
