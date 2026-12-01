import { useAppStore } from "@/stores/AppStore"
import { observer } from "mobx-react-lite"
import { PageContent } from "./pageContent/PageContent"
import { ActivityContent } from "./activityContent/ActivityContent"
import { Assistant } from "@/features/assistant/Assistant"


export const MainContent = observer(() => {
    const app = useAppStore()

    return (
        <main style={{position: 'relative', display: 'flex', flexDirection: 'column', flex: 1, minHeight: 0, minWidth: 0}}>
            {app.screen == "page" && <PageContent/>}
            {app.screen == "activity" && <ActivityContent/>}
            <Assistant/>
        </main>
    )
})
