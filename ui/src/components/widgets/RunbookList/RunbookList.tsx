import { observer } from "mobx-react-lite"
import { Key, useContext, useEffect, useState } from "react"
import clsx from "clsx"
import { useNavigate } from "react-router-dom"
import { IconCursorText, IconDots, IconPlus, IconTrash } from "@tabler/icons-react"


import { Button } from "@/components/Button"
import { GridList, Item } from '../../GridList/GridList'
import { OrgContext, RootContext, WorkspaceContext } from "../../../contexts.js"
import { AriaButton } from "@/components/AriaButton/AriaButton"
import { Popover } from "@/components/Popover/Popover"
import { Menu, MenuItem, MenuTrigger } from "@/components/Menu/Menu"
import { Icon } from "@/components/Icon"
import { Runbook } from "@/stores/Runbook"
import { DialogTrigger, Heading, Separator } from "react-aria-components"
import { Modal } from "@/components/Modal"
import { RJSFSchema, UiSchema } from "@rjsf/utils"
import validator from '@rjsf/validator-ajv8'
import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { createViewModel } from "mobx-utils"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { Text } from "@/components/Text/Text"
import { Dialog } from "@/components/Dialog/Dialog"
import { Content } from "@/components/Content/Content"
import { AlertDialog } from "@/components/AlertDialog/AlertDialog"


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

    console.log(runbooks.runbooks)

    const listItems = runbooks.runbooks.slice().map(r => ({
        id: r.id,
        name: r.name,
        runbook: r
    }))

    console.log('List items', listItems)

    const selectedKeys = workspaceCtx.activeRunbook ? [workspaceCtx.activeRunbook.id] : []

    return (
        <div className="sw-scroller h-full">
        <GridList aria-label="Favorite pokemon" selectedKeys={selectedKeys} selectionMode="single" items={listItems} onSelectionChange={(id) => {
            if (id == 'all' || id.size == 0) return
            console.log(id)
            const key = id.entries().next().value[0]
            const runbook = runbooks.runbooks.find(r => r.id == key)
            if (runbook) navigate(`/${runbook.orgId}/${runbook.workspaceId}/${runbook.id}`)
        }}>
            {(item) => (
                <Item className="react-aria-Item !cursor-pointer" textValue="Foo" id={item.id}>
                    {item.name}
                    <RunbookItemMenu runbook={item.runbook}/>
                </Item>
            )}
        </GridList>
        </div>
    )
}) as React.FunctionComponent
RunbookList.displayName = 'RunbookList'


interface RunbookItemMenuProps {
    runbook: Runbook
}

const RunbookItemMenu = observer(({runbook}: RunbookItemMenuProps) => {
    const [isEditOpen, setIsEditOpen] = useState(false)
    const [isDeleteOpen, setIsDeleteOpen] = useState(false)

    const handleSelect = (id: Key) => {
        if (id == 'rename') {
            setIsEditOpen(true)
        }
        if (id == 'delete') {
            setIsDeleteOpen(true)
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