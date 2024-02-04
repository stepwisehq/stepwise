import { FormEvent, useContext, useRef, useState } from "react"
import { StepWiseEditorContext } from "../context"
import { observer } from "mobx-react-lite"
import { Icon, IconLink } from "@tabler/icons-react"
import { StepWiseEditor } from "@/stores/StepWiseEditor"
import { SwTooltip, SwTooltipTrigger } from "@/components/Tooltip/Tooltip"
import { Form } from "react-aria-components"
import { SwPopover } from "@/components/Popover/Popover"
import { SwButton, SwToggleButton } from "@/components"
import { Dialog } from "@/components/Dialog/Dialog"
import { SwTextField } from "@/components/TextField/TextField"
import { SwInput } from "@/components/TextField/Input"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"


export interface ControlBaseProps {
    onChange(editor?: StepWiseEditor): void
    isActive(editor?: StepWiseEditor): boolean
    isDisabled?: (editor?: StepWiseEditor) => boolean
    icon: Icon
    label: string
}

export const Link = observer(() => {
    const editor = useContext(StepWiseEditorContext)

    const [isOpen, setIsOpen] = useState(false)

    const ref = useRef<HTMLButtonElement>(null)

    // const active = isActive(editor || undefined)

    const isDisabled = !Array.from(editor?.proseCache.obj.selectedNodeTypes.keys() || []).every(n => n == editor?.tipTap.schema.nodes['text'])
    const isActive = editor?.proseCache.obj.activeMarkTypes.has(editor?.tipTap.schema.marks['link'])

    return (<>
        <SwTooltipTrigger>
            <SwToggleButton isSelected={isActive} isDisabled={isDisabled} ref={ref} isQuiet onPress={() => setIsOpen(!isOpen)}>
                <IconLink size={20} className="m-1" />
            </SwToggleButton>
            <SwTooltip>
                "Link"
            </SwTooltip>
        </SwTooltipTrigger>
        <SwPopover triggerRef={ref} isOpen={isOpen} onOpenChange={v => {console.log('Open change'); setIsOpen(v)}} >
            <LinkForm onCancel={() => { editor?.tipTap.chain().focus().run(); setIsOpen(false)}} onSubmit={(url) => { editor?.tipTap.chain().focus().toggleLink({href: url}).run(); setIsOpen(false) }}/>
        </SwPopover>
    </>)
})

const LinkForm = ({onSubmit, onCancel}: {onSubmit: (url: string) => void, onCancel: () => void}) => {
    const url = useRef<HTMLInputElement>(null)

    return (
        <Dialog className="p-2">
            <Form onSubmit={(e) => {
                e.preventDefault()
                onSubmit(url.current?.value ?? '')
            }}>
                <SwTextField label="Link Url" ref={url}/>
                <SplitGroup className="mt-2">
                    <div/>
                    <div>
                        <SwButton size="sm" className="mr-2" onPress={onCancel}>Cancel</SwButton>
                        <SwButton size="sm" type="submit" variant="primary">Create</SwButton>
                    </div>
                </SplitGroup>
            </Form>
        </Dialog>
    )
}