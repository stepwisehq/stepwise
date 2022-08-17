import React from 'react'
import ReactDOM from 'react-dom'
import './index.css'
import App from './App'
import Shell from './screens/Shell'
import { MantineProvider } from '@mantine/core'

ReactDOM.render(
  <React.StrictMode>
    <MantineProvider withGlobalStyles withNormalizeCSS>
      <Shell />
    </MantineProvider>
  </React.StrictMode>,
  document.getElementById('root')
)
