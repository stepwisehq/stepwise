import { observer } from "mobx-react-lite"
import { Select, Item } from "@/components/Select/Select"
import { useThemeCtx } from "@/stores/Theme"


export const ThemePicker = observer(() => {
    const theme = useThemeCtx()

    const onChange = (key: React.Key) => {
        console.log('Changing theme to', key)
        theme.setUserPreference(key as any)
    }

    return (
        <div className="p-2">
            <Select label="Theme" selectedKey={theme.userPreference} onSelectionChange={onChange}>
                <Item id="system">System</Item>
                <Item id="light">Light</Item>
                <Item id="dark">Dark</Item>
            </Select>
        </div>
    )
})