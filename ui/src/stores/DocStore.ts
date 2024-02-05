import { StepWise } from "@/client"
import { action, makeAutoObservable, observable } from "mobx"
import { createUseStore } from "./util"
import { serial } from "@/util/async"
import { CommitJSON, NodeJSON } from "@stepwisehq/prosemirror-collab-commit/collab-commit"


export class DocStore {
    @observable accessor byId = new Map<string, IDoc>

    constructor(readonly sw: StepWise) {}

    async publish(doc: IDoc) {
        await this.sw.docPublish(doc.id, doc.orgId)
    }

    @action async load(doc: IDoc) {
        const material = await this._load(doc.id)
        this.byId.set(doc.id, new Doc({
            id: doc.id,
            orgId: doc.orgId,
            content: material.baseDoc,
            version: material.version,
            commits: material.commits
        }))
        console.log(material)
    }
    @serial private async _load(docId: string) {
        return await this.sw.docMaterialGet(docId)
    }

    async preLoad(doc: IDoc) {
        await this.load(doc)
    }
}
export const [DocStoreCtx, useDocStore] = createUseStore(DocStore)

export interface IDoc {
    id: string
    orgId: number
    version: number
    content?: NodeJSON | string
    commits: CommitJSON[]
}

export class Doc implements IDoc {
    id!: string
    orgId!: number
    version = 0
    content!: NodeJSON | string
    commits: CommitJSON[] = []

    constructor(spec: IDoc) {
        makeAutoObservable(this)

        this.fromSpec(spec)
    }

    fromSpec(spec: IDoc) {
        Object.assign(this, spec)
    }
}