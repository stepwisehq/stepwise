import { EChart } from "@/components/EChart/EChart";
import { WorkflowHistory } from "@/components/widgets/charts/workflow/WorkflowHistory";
import { WorkflowMonthly } from "@/components/widgets/charts/workflow/WorkflowMonthly";

export const ActivityContent = () =>
    <div className="flex bg-sky-50 h-full w-full gap-4 pt-6 px-4">
        <div className="w-48 h-full grow-0 shrink-0 border border-red-500">Activity</div>
        <div className="flex flex-col grow gap-4">
            <div className="h-48 rounded-md bg-white">Top</div>
            <div className="flex gap-4 h-48">
                <div className="rounded-md grow bg-white">
                    <WorkflowMonthly/>
                </div>
                <div className="rounded-md grow bg-white">
                    <WorkflowHistory/>
                </div>
            </div>
        </div>
    </div>