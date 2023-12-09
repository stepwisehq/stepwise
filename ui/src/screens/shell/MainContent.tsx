import { useAppStore } from "@/stores/AppStore";
import { observer } from "mobx-react-lite";
import { RunbookContent } from "./runbookContent/RunbookContent";
import { ActivityContent } from "./activityContent/ActivityContent";
import { useEffect } from "react";


export const MainContent = observer(() => {
    const app = useAppStore()

    useEffect(() => {console.log('Main content')})

    switch (app.screen) {
    case "runbook":
        return <RunbookContent/>
    case "activity":
        return <ActivityContent/>
    }
})