import { RootStore } from "@/stores/Root"
import { Decorator } from "@storybook/react"
import { StoryClient } from "./StoryClient"
import { createMemoryRouter } from "react-router-dom"
import { RootContext } from "@/contexts"


export const StoryRoot = (): Decorator => (Story) => {
    const rootStore = new RootStore(StoryClient, createMemoryRouter([{}]))
    console.log("StoryRoot")
    return <RootContext.Provider value={rootStore}>
        <Story/>
    </RootContext.Provider>
}
