import { observer } from "mobx-react-lite"
import { Key, useContext, useEffect, useState } from "react"
import { useNavigate } from "react-router-dom"
import { IconCursorText, IconDots, IconDragDrop, IconPencil, IconTrash } from "@tabler/icons-react"


import { OrgContext, RootContext, WorkspaceContext } from "../../../contexts.js"
import { AriaButton } from "@/components/AriaButton/AriaButton"
import { Popover } from "@/components/Popover/Popover"
import { Menu, MenuItem, MenuTrigger } from "@/components/Menu/Menu"
import { Icon } from "@/components/Icon"
import { Runbook, RunbookMoveOp } from "@/stores/Runbook"
import { Heading, Separator, useDragAndDrop } from "react-aria-components"
import { Modal } from "@/components/Modal"
import { RJSFSchema, UiSchema } from "@rjsf/utils"
import validator from '@rjsf/validator-ajv8'
import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { createViewModel } from "mobx-utils"
import { Text } from "@/components/Text/Text"
import { Dialog } from "@/components/Dialog/Dialog"
import { AlertDialog } from "@/components/AlertDialog/AlertDialog"
import { DndTreeGridList } from "@/components/TreeGridList/TreeGridList"
import { WorkspaceCtx } from "@/stores/WorkspaceCtx"


interface RunbookListItem {
    id: number
    name: string
    runbook: Runbook
    children: RunbookListItem[]
}

export const RunbookList = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks

    const navigate = useNavigate()

    useEffect(() => {
        if (!orgCtx.orgId) return
        runbooks.load(orgCtx.orgId)
    }, [orgCtx.orgId])

    const runbookToItem = (runbook: Runbook): RunbookListItem => ({
        id: runbook.id,
        name: runbook.name,
        runbook: runbook,
        children: runbook.children.map(runbookToItem)
    })

    const listItems = runbooks.runbookRoots.slice().map(runbookToItem)

    console.log('List items', listItems)

    const selectedKeys = workspaceCtx.activeRunbook ? [workspaceCtx.activeRunbook.id] : []

    console.log("Runbooks", runbooks)

    const { dragAndDropHooks: dnd } = useDragAndDrop({
        getItems: (keys) => {
            return [...keys].map(k => ({
                "sw/runbook": JSON.stringify(runbooks.runbooksById.get(Number(k))!.toSpec()),
                [`sw/runbook/id/${k}`]: k as string,
                "text/plain": k as string
            }))
        },
        acceptedDragTypes: ['sw/runbook'],
        onItemDrop: async (e) => {
            console.log("Drop", e)
            const targetRunbook = runbooks.runbooksById.get(Number(e.target.key))!

            const items = (await Promise.all(e.items.map(async (item) => {
                const runbook = item.kind == 'text' ? JSON.parse(await item.getText("sw/runbook")) : null
                return runbook
            }))).filter(r => r) as Runbook[]
            const sourceRunbook = runbooks.runbooksById.get(items[0].id)!

            runbooks.moveRunbook(sourceRunbook, targetRunbook, RunbookMoveOp.InsertInto)
        },
        onInsert: async (e) => {
            const targetRunbook = runbooks.runbooksById.get(Number(e.target.key))!
            const items = (await Promise.all(e.items.map(async (item) => {
                const runbook = item.kind == 'text' ? JSON.parse(await item.getText("sw/runbook")) : null
                return runbook
            }))).filter(r => r) as Runbook[]

            const sourceRunbook = runbooks.runbooksById.get(items[0].id)!

            if (e.target.dropPosition === 'before') {
                runbooks.moveRunbook(sourceRunbook, targetRunbook, RunbookMoveOp.InsertBefore)
            } else if (e.target.dropPosition === 'after') {
                runbooks.moveRunbook(sourceRunbook, targetRunbook, RunbookMoveOp.InsertAfter)
            }
        },
        onReorder(e) {
            console.log("Reorder", e)
            const sourceKey = [...e.keys.values()][0]
            const targetKey = e.target.key
            const sourceRunbook = runbooks.runbooksById.get(Number(sourceKey))!
            const targetRunbook = runbooks.runbooksById.get(Number(targetKey))!

            if (e.target.dropPosition === 'before') {
                runbooks.moveRunbook(sourceRunbook, targetRunbook, RunbookMoveOp.InsertBefore)
            } else if (e.target.dropPosition === 'after') {
                runbooks.moveRunbook(sourceRunbook, targetRunbook, RunbookMoveOp.InsertAfter)
            }
        },
        getDropOperation: (target, {types}: any, allowedOps) => {
            console.log(target, types, allowedOps)

            if (target.type !== 'item') return 'cancel'

            const typeSet = types as Set<string>
            const keyType = [...typeSet.values()].find(t => t.startsWith('sw/runbook/id/'))
            if (!keyType) return 'cancel'
            const key = Number(keyType.split('/').at(-1))

            if (target.key == key) return 'cancel'

            const sourceRunbook = runbooks.runbooksById.get(key)!
            const targetRunbook = runbooks.runbooksById.get(Number(target.key))!

            if (target.dropPosition == 'before' && targetRunbook.prevousSibling == sourceRunbook) return 'cancel'
            if (target.dropPosition == 'after' && targetRunbook.nextSibling == sourceRunbook) return 'cancel'
            if (targetRunbook.ancestors.includes(sourceRunbook)) return 'cancel'
            if (sourceRunbook.parent == targetRunbook) return 'cancel'

            return 'move'
        },
        shouldAcceptItemDrop(target, types) {
            return true
        },
        renderDragPreview: (items) => (
            <div className="rounded bg-blue-500 text-white p-2">
                {items[0]['text/plain']}
                <span className="bg-white ml-4 text-black min-w-[20px]">{items.length}</span>
            </div>
        )
    })


    return (
        <div className="sw-scroller h-full">
        <DndTreeGridList
            aria-label="Runbooks"
            selectedKeys={selectedKeys}
            selectionMode="single"
            initialList={listItems}
            dragAndDropHooks={dnd}
            onSelectionChange={(id) => {
                if (id == 'all' || id.size == 0) return
                console.log(id)
                const key = id.entries().next().value[0]
                const runbook = runbooks.runbooks.find(r => r.id == key)
                workspaceCtx.setActiveRunbook(runbook!)
                if (runbook) navigate(`/${runbook.orgId}/${runbook.workspaceId}/${runbook.id}`)
        }}>
            {(item, props) => (<>
                <AriaButton slot="drag">
                    <IconDragDrop size={20}/>
                </AriaButton>
                <span className="truncate">{item.name}</span>
                <RunbookItemMenu runbook={item.runbook} workspace={workspaceCtx}/>
            </>)}
        </DndTreeGridList>
        </div>
    )
}) as React.FunctionComponent
RunbookList.displayName = 'RunbookList'


interface RunbookItemMenuProps {
    runbook: Runbook
    workspace: WorkspaceCtx
}

const RunbookItemMenu = observer(({runbook, workspace}: RunbookItemMenuProps) => {
    const [isEditOpen, setIsEditOpen] = useState(false)
    const [isDeleteOpen, setIsDeleteOpen] = useState(false)

    const handleSelect = (id: Key) => {
        if (id == 'rename') {
            setIsEditOpen(true)
        }
        if (id == 'delete') {
            setIsDeleteOpen(true)
        }

        if (id == 'create') {
            workspace.createRunbook(runbook.orgId, runbook)
        }
    }

    return (
    <MenuTrigger>
        <AriaButton isQuiet><Icon icon={IconDots}/></AriaButton>
        <Popover>
            <Menu autoFocus={true} onAction={handleSelect}>
                <MenuItem id="rename">
                    <Icon icon={IconCursorText}/>
                    <Text slot="label">Rename</Text>
                </MenuItem>
                <MenuItem id="create">
                    <Icon icon={IconPencil}/>
                    <Text slot="label">Create Child</Text>
                </MenuItem>
                <MenuItem id="delete" data-danger="true">
                    <Icon icon={IconTrash}/>
                    <Text slot="label">Delete</Text>
                </MenuItem>
            </Menu>
        </Popover>
        {isEditOpen && <RunbookEditModal isOpen={isEditOpen} runbook={runbook} close={() => setIsEditOpen(false)}/>}
        {isDeleteOpen && <RunbookDeleteModal isOpen={isDeleteOpen} runbook={runbook} close={() => setIsDeleteOpen(false)}/>}
    </MenuTrigger>)
})


const schema: RJSFSchema = {
    type: 'object',
    required: [
        "name",
    ],
    properties: {
        name: {
            type: "string",
            title: "Name"
        },
    }
  };

  const uiSchema: UiSchema = {
    name: {
        "ui:autofocus": true,
    },
    "ui:submitButtonOptions": {
        submitText: "Save"
    }
}

interface RunbookActionProps {
    isOpen: boolean
    runbook: Runbook
    close: () => void
}

const RunbookDeleteModal = observer(({isOpen, runbook, close}: RunbookActionProps) => {
    const runbooks = useContext(RootContext)!.runbooks

    const onSubmit = () => {
        runbooks.delete(runbook)
    }

    return (
        <AlertDialog
            title="Delete runbook"
            isOpen={isOpen}
            primaryActionLabel="Delete"
            secondaryActionLabel="Cancel"
            onPrimaryAction={onSubmit}
            onSecondaryAction={close}>
            Are you sure you would like to delete this runbook? Deleting the runbook will also
            delete all of its associated [stuff].
        </AlertDialog>
    )
})


const RunbookEditModal = observer(({isOpen, runbook, close}: RunbookActionProps) => {
    const [vm] = useState(createViewModel(runbook))
    const formData = { name: vm.name }

    const runbooks = useContext(RootContext)!.runbooks

    const onSubmit = (data: Partial<Runbook>) => {
        runbooks.save(vm).then(() => vm.submit())
        close()
    }

    return (
        <Modal isOpen={isOpen} isDismissable isKeyboardDismissDisabled onOpenChange={close}>
            <Dialog>
                <Heading slot="heading">Rename</Heading>
                <Separator slot="separator"/>
                <SchemaForm
                    schema={schema}
                    uiSchema={uiSchema}
                    formData={formData}
                    onChange={(e, id) => Object.assign(vm, e.formData)}
                    onSubmit={({formData}) => onSubmit(formData)}
                    validator={validator}
                >
                    <div className="mt-8 flex flex-row-reverse gap-x-4">
                        <div><AriaButton onPress={close}>Cancel</AriaButton></div>
                        <div><AriaButton variant="primary" isDisabled={!vm.isDirty} type="submit">Save</AriaButton></div>
                    </div>
                </SchemaForm>
            </Dialog>
        </Modal>
    )
})