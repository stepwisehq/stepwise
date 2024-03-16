import { StepWiseClient } from '@/client'
import * as Dev from '../dev.json'
import { JwtTokenProvider } from '@/client/JwtTokenProvider'

export const StoryClient = new StepWiseClient("https://localhost:5000", Dev.org, {credential: new JwtTokenProvider(Dev.jwt)})