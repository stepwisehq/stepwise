import { createMemoryHistory, RouterContextProvider } from '@tanstack/react-router'
import { useState, type PropsWithChildren } from 'react'
import { createAppRouter } from '@/routes'

export const createStoryRouter = () => createAppRouter(createMemoryHistory())

export function StoryRouter({children}: PropsWithChildren) {
    const [router] = useState(createStoryRouter)
    return <RouterContextProvider router={router}>{children}</RouterContextProvider>
}
