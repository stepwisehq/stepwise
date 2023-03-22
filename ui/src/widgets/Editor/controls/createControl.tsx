import React, { forwardRef, useContext } from 'react';
// import { useRichTextEditorContext } from '../../RichTextEditor.context';
// import { RichTextEditorLabels } from '../../labels';
// import { PremadeControlProps } from '../Control/Control';
import { ControlBase } from './ControlBase'
import { StepWiseEditorContext } from '../context';
import { observer } from 'mobx-react-lite';
import { StepWiseEditor } from '@/stores/StepWiseEditor';

interface CreateControlProps {
  label: string
  icon: React.FC<{ size: number }>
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