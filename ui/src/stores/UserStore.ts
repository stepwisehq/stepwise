import { StepWise } from "@/client"


export class UserStore {
    constructor(readonly sw: StepWise) {}

    async search(orgId: number, query: string) {
        return await this.sw.userList(orgId, {query})
    }
}