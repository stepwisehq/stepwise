import { RootContext } from "@/contexts";
import { Header, Input, Space, Switch, TextInput, Title } from "@mantine/core";
import { observer } from "mobx-react-lite";
import { useContext } from "react";


export const StepSettings = observer(() => {
    const rootStore = useContext(RootContext)!
    const {runbooks, workflows} = rootStore

    const runbook = runbooks.selectedRunbook
    const step = workflows.workflows[0].selectedStep

    if (!runbook || !step) return <></>

    const wf = runbook

    return (
        <div>
            <Title order={2}>{step.name}</Title>
            <TextInput
                label="Label"
            />
            <Space h="md"/>
            <TextInput
                label="Description"
            />
            <Space h="md"/>
            <Switch label="Pause after"/>
        </div>    
    )
})