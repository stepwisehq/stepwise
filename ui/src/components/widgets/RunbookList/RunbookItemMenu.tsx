import { AlertDialog } from "@/components/AlertDialog/AlertDialog"
import { SwButton } from "@/components/Button"
import { Dialog } from "@/components/Dialog/Dialog"
import { Icon } from "@/components/Icon"
import { Menu, MenuItem, MenuTrigger } from "@/components/Menu/Menu"
import { Modal } from "@/components/Modal"
import { Popover } from "@/components/Popover/Popover"
import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { Text } from "@/components/Text/Text"
import { RootContext } from "@/contexts"
import { Runbook } from "@/stores/Runbook"
import { WorkspaceCtx } from "@/stores/WorkspaceCtx"
import { RJSFSchema, UiSchema } from "@rjsf/utils"
import validator from '@rjsf/validator-ajv8'
import { IconCursorText, IconDots, IconPencil, IconTrash } from "@tabler/icons-react"
import clsx from "clsx"
import { observer } from "mobx-react-lite"
import { createViewModel } from "mobx-utils"
import { Key, useContext, useState } from "react"
import { Heading, Separator } from "react-aria-components"
import { MenuTriggerProps } from "react-stately"

export interface RunbookItemMenuProps extends MenuTriggerProps {
    runbook: Runbook
    workspace: WorkspaceCtx
    isHidden?: boolean
}

export const RunbookItemMenu = observer(({runbook, workspace, isHidden = false, ...otherProps}: RunbookItemMenuProps) => {
    const [isEditOpen, setIsEditOpen] = useState(false)
    const [isDeleteOpen, setIsDeleteOpen] = useState(false)

    const canCreateChild = (runbook.ancestors.length < 2)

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
    <MenuTrigger {...otherProps}>
        <SwButton isQuiet isHidden={isHidden}><Icon icon={IconDots}/></SwButton>
        <Popover>
            <Menu autoFocus={true} onAction={handleSelect}>
                <MenuItem id="rename">
                    <Icon icon={IconCursorText}/>
                    <Text slot="label">Rename</Text>
                </MenuItem>
                {canCreateChild && <MenuItem id="create">
                    <Icon icon={IconPencil}/>
                    <Text slot="label">Create Child</Text>
                </MenuItem>}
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
}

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


export const RunbookEditModal = observer(({isOpen, runbook, close}: RunbookActionProps) => {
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
                        <div><SwButton onPress={close}>Cancel</SwButton></div>
                        <div><SwButton variant="primary" isDisabled={!vm.isDirty} type="submit">Save</SwButton></div>
                    </div>
                </SchemaForm>
            </Dialog>
        </Modal>
    )
})