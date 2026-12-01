import { StepWiseClient } from '@/client'

export const StoryClient = new StepWiseClient(location.origin)

export async function loadStoryClient() {
    const auth = (await StoryClient.authGet()).data
    const developer = auth.developmentUsers.find(user => user.displayName === 'Developer')
    if (!developer) throw new Error('Connected stories require a StepWise development server with the Developer persona enabled.')

    const user = (await StoryClient.authDevelopmentLogin({ developmentLoginDto: {userId: developer.id} })).data
    StoryClient.xSwOrgId = user.orgId
    return {user}
}
