import { useContext } from "react"

import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwText } from "@/components/Text/Text"
import { observer } from "mobx-react-lite"

import { RootContext, WorkspaceContext } from "../../../../contexts.js"

import { PromptStep } from "@/stores/WorkflowDefinition"

interface StepEditButtonProps {
  onPress: () => void
  step: PromptStep
}

export const StepEditButton = observer(({step}: StepEditButtonProps) => {
  const workspaceCtx = useContext(WorkspaceContext)!
  const workflow = workspaceCtx.activeWorkflow
 
  const variant = 'secondary'
  const style =  'outline'
  if(workspaceCtx.mode == 'Write'){
    return (
    
      <SwButton onPress={() => {workflow.selectedStep = step}} size="sm" style={style} variant={variant}>
      <SwText>Edit</SwText>
      </SwButton>
    )
  }

})
