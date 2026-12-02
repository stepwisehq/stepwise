import { useAppStore } from "@/stores/AppStore"
import { observer } from "mobx-react-lite"
import { PageContent } from "./pageContent/PageContent"
import { ActivityContent } from "./activityContent/ActivityContent"
import { Assistant } from "@/features/assistant/Assistant"


export const MainContent = observer(() => {
    const app = useAppStore()

    return (
        <main className="relative flex flex-col flex-1 min-h-0 min-w-0 gap-[var(--sw-shell-panel-gap)] p-[var(--sw-shell-panel-gap)]">
            {app.screen == "page" && <PageContent/>}
            {app.screen == "activity" && <ActivityContent/>}
            <Assistant/>
        </main>
    )
})
