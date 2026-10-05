import { SwAlertDialog } from "@/components/AlertDialog/AlertDialog"
import { SwButton } from "@/components/Button"
import { Dialog } from "@/components/Dialog/Dialog"
import { Icon } from "@/components/Icon"
import { SwMenu, SwMenuItem, SwMenuTrigger } from "@/components/Menu/Menu"
import { Modal } from "@/components/Modal"
import { SwPopover } from "@/components/Popover/Popover"
import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { SwText } from "@/components/Text/Text"
import { RootContext, useWorkspaceCtx } from "@/contexts"
import { Page } from "@/stores/Page"
import { WorkspaceCtx } from "@/stores/WorkspaceCtx"
import { RJSFSchema, UiSchema } from "@rjsf/utils"
import validator from '@rjsf/validator-ajv8'
import { IconCursorText, IconDots, IconFileText, IconListCheck, IconTrash } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { createViewModel } from "mobx-utils"
import { Key, useContext, useState } from "react"
import { Heading, Separator } from "react-aria-components"
import { MenuTriggerProps } from "react-stately"

export interface PageItemMenuProps extends MenuTriggerProps {
    page: Page
    workspace: WorkspaceCtx
    isHidden?: boolean
}

export const PageItemMenu = observer(({page, workspace, isHidden = false, ...otherProps}: PageItemMenuProps) => {
    const [isEditOpen, setIsEditOpen] = useState(false)
    const [isDeleteOpen, setIsDeleteOpen] = useState(false)

    const canCreateChild = (page.ancestors.length < 2)

    const handleSelect = (id: Key) => {
        if (id == 'rename') {
            setIsEditOpen(true)
        }
        if (id == 'delete') {
            setIsDeleteOpen(true)
        }

        if (id == 'create-document') workspace.createPage(false, page)
        if (id == 'create-runbook') workspace.createPage(true, page)
    }

    return (
    <SwMenuTrigger {...otherProps}>
        <SwButton aria-label={`Page actions for ${page.name}`} className="text-inherit dark:text-inherit" isQuiet isHidden={isHidden}><Icon icon={IconDots}/></SwButton>
        <SwPopover>
            <div className="p-2">
                <SwMenu autoFocus={true} onAction={handleSelect}>
                    <SwMenuItem id="rename">
                        <Icon icon={IconCursorText}/>
                        <SwText slot="label">Rename</SwText>
                    </SwMenuItem>
                    {canCreateChild && <SwMenuItem id="create-document">
                        <Icon icon={IconFileText}/>
                        <SwText slot="label">New child document</SwText>
                    </SwMenuItem>}
                    {canCreateChild && <SwMenuItem id="create-runbook">
                        <Icon icon={IconListCheck}/>
                        <SwText slot="label">New child runbook</SwText>
                    </SwMenuItem>}
                    <SwMenuItem id="delete" data-danger="true">
                        <Icon icon={IconTrash}/>
                        <SwText slot="label">Delete</SwText>
                    </SwMenuItem>
                </SwMenu>
            </div>
        </SwPopover>
        {isEditOpen && <PageRenameModal isOpen={isEditOpen} page={page} close={() => setIsEditOpen(false)}/>}
        {isDeleteOpen && <PageDeleteModal isOpen={isDeleteOpen} page={page} close={() => setIsDeleteOpen(false)}/>}
    </SwMenuTrigger>)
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

interface PageActionProps {
    isOpen?: boolean
    page: Page
    close?: () => void
}

export const PageDeleteModal = observer(({isOpen, page, close}: PageActionProps) => {
    const workspace = useWorkspaceCtx()

    const onSubmit = () => {
        workspace.deletePage(page)
    }

    return (
        <SwAlertDialog
            variant="destructive"
            onOpenChange={close}
            title="Delete page"
            isOpen={isOpen}
            primaryActionLabel="Delete"
            secondaryActionLabel="Cancel"
            onPrimaryAction={onSubmit}
            onSecondaryAction={close}>
            Are you sure you would like to delete this page? Deleting the page will also
            delete all of its associated [stuff].
        </SwAlertDialog>
    )
})


export const PageRenameModal = observer(({isOpen, page, close}: PageActionProps) => {
    const [vm] = useState(createViewModel(page))
    const formData = { name: vm.name }

    const pages = useContext(RootContext)!.pages

    const onSubmit = (data: Partial<Page>) => {
        pages.save(vm).then(() => vm.submit())
    }

    return (
        <Modal isOpen={isOpen} isDismissable isKeyboardDismissDisabled onOpenChange={close}>
            <Dialog>
                {({close}) => <>
                    <Heading slot="title">Rename</Heading>
                    <Separator slot="separator"/>
                    <SchemaForm
                        schema={schema}
                        uiSchema={uiSchema}
                        formData={formData}
                        onChange={(e, id) => Object.assign(vm, e.formData)}
                        onSubmit={({formData}) => {onSubmit(formData); close()}}
                        validator={validator}
                    >
                        <div className="mt-8 flex flex-row-reverse gap-x-4">
                            <div><SwButton onPress={close}>Cancel</SwButton></div>
                            <div><SwButton variant="primary" isDisabled={!vm.isDirty} type="submit">Save</SwButton></div>
                        </div>
                    </SchemaForm>
                </>}
            </Dialog>

        </Modal>
    )
})
