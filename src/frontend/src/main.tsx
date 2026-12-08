
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { ToastContainer } from 'react-toastify'
import 'react-toastify/dist/ReactToastify.css'
import './index.css'

import './shared/i18n'

import App from './App'
import QueryProvider from './app/providers/QueryProvider'
import ThemeProvider from './app/providers/ThemeProvider'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryProvider>
      <ThemeProvider>
        <App />

        <ToastContainer
          position="top-right"
          autoClose={3000}
          theme="colored"
          newestOnTop
          closeOnClick
          pauseOnHover
        />
      </ThemeProvider>
    </QueryProvider>
  </StrictMode>,
)
