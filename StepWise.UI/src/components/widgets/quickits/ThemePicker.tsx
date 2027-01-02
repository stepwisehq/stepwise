import { observer } from "mobx-react-lite"
import { SwSelect, SwSelectItem } from "@/components/Select/Select"
import { UserPreference, useThemeCtx } from "@/stores/Theme"

export const ThemeQuickit = () => (
    <div className="p-2">
        <ThemePicker />
    </div>
)

export const ThemePicker = observer(() => {
    const theme = useThemeCtx()

    return <SwSelect label="Theme" selectedKey={theme.userPreference} onSelectionChange={key => {
        if (key) theme.setUserPreference(key as UserPreference)
    }}>
        <SwSelectItem id="system">System</SwSelectItem>
        <SwSelectItem id="light">Light</SwSelectItem>
        <SwSelectItem id="dark">Dark</SwSelectItem>
    </SwSelect>
})
