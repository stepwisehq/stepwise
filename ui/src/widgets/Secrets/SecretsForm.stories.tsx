import type { Meta, StoryObj } from '@storybook/react'
import { useState } from 'react'
import { StepWiseClient } from '@/client'
import { SecretCtx, SecretStore } from '@/stores/SecretStore'
import { CreateButton } from './Secrets'

function SecretForm() {
    const [secrets] = useState(() => new SecretStore(new StepWiseClient('http://localhost', 1)))
    return <SecretCtx.Provider value={secrets}><CreateButton /></SecretCtx.Provider>
}

const meta = {title: 'Widgets/Secret Form', component: SecretForm} satisfies Meta<typeof SecretForm>
export default meta
type Story = StoryObj<typeof meta>
export const Create: Story = {}
