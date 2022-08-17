import { Header, Input, Space, Switch, TextInput, Title } from "@mantine/core";


export default function StepSettings() {
    return (
        <div>
            <Title order={2}>Notify Users</Title>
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
}