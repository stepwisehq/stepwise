import { ControlBase } from './ControlBase'
import { StepWiseEditor } from '@/stores/StepWiseEditor'
import { Icon } from '@tabler/icons-react'

interface CreateControlProps {
  label: string
  icon: Icon
  isActive(editor?: StepWiseEditor): boolean
  onChange(editor?: StepWiseEditor): void
}

export const createControl = ({ label, isActive, onChange, icon }: CreateControlProps) => () => {
    // const { editor, labels } = useRichTextEditorContext();
    // const _label = labels[label] as string;
    return (
    <ControlBase
        // aria-label={_label}
        // title={_label}
        isActive={isActive}
        onChange={onChange}
        icon={icon}
    />
    )
}