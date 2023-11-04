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
            <Select label="Theme" selectedKey={theme.theme} onSelectionChange={onChange}>
                <Item id="system"><span className="p-1">System</span></Item>
                <Item id="light"><span className="p-1">Light</span></Item>
                <Item id="dark"><span className="p-1">Dark</span></Item>
            </Select>
        </div>
    )
})