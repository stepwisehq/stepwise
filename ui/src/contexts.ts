import { createContext } from "react"
import { RootStore } from "./stores/Root.js"


export const RootContext = createContext<RootStore | null>(null)