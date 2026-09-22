import { StepWiseClient } from '@/client'

export const StoryClient = new StepWiseClient(location.origin, 0, {allowInsecureConnection: true})

export async function loadStoryClient() {
    const auth = await StoryClient.authGet()
    const developer = auth.developmentUsers.find(user => user.displayName === 'Developer')
    if (!developer) throw new Error('Connected stories require a StepWise development server with the Developer persona enabled.')

    const user = await StoryClient.authDevelopmentLogin({userId: developer.id})
    StoryClient.xSwOrgId = user.orgId
    return {user}
}
