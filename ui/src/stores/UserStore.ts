import { StepWise } from "@/client"
import { createUseStore } from "./util"


export class UserStore {
    constructor(readonly sw: StepWise) {}

    async search(orgId: number, query: string) {
        return await this.sw.userList(orgId, {query})
    }
}

export const [UserCtx, useUserCtx] = createUseStore(UserStore)