import { ControlBase } from './ControlBase'
import { StepWiseEditor } from '@/stores/StepWiseEditor'
import { Icon } from '@tabler/icons-react'

export interface CreateControlProps {
    label: string
    icon: Icon
    isDisabled?: (editor?: StepWiseEditor) => boolean
    isActive(editor?: StepWiseEditor): boolean
    onChange(editor?: StepWiseEditor): void
}

export const createControl = ({ label, isActive, onChange, icon, isDisabled }: CreateControlProps) => () => {
    // const { editor, labels } = useRichTextEditorContext();
    // const _label = labels[label] as string;
    return (
    <ControlBase
        // aria-label={_label}
        // title={_label}
        isActive={isActive}
        isDisabled={isDisabled}
        onChange={onChange}
        icon={icon}
    />
    )
}