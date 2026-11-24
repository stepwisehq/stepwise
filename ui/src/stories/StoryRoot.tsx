import { createStoryRouter } from '@/stories/StoryRouter'
import { RootStore } from "@/stores/Root"
import { Decorator } from "@storybook/react"
import { StoryClient } from "./StoryClient"
import { RootContext } from "@/contexts"


export const StoryRoot = (): Decorator => (Story) => {
    const rootStore = new RootStore(StoryClient, createStoryRouter())
    console.log("StoryRoot")
    return <RootContext.Provider value={rootStore}>
        <Story/>
    </RootContext.Provider>
}
