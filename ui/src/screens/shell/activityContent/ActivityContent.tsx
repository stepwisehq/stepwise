import { EChart } from "@/components/EChart/EChart";
import { WorkflowHistory } from "@/components/widgets/charts/workflow/WorkflowHistory";
import { WorkflowMonthly } from "@/components/widgets/charts/workflow/WorkflowMonthly";

export const ActivityContent = () => 



    <div className="grow min-h-0 grid grid-cols-4 grid-rows-4">
        <WorkflowMonthly/>
        <WorkflowHistory/>
    </div>