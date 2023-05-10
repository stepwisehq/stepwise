import { AriaTextField } from "@/components/AriaTextField/TextField"
import { Button } from "@/components/Button"
import { SearchField } from "@/components/Input/SearchField"
import { TextField } from "@/components/Input/TextField"
import { Link } from "@/components/Link"
import { ModalTrigger } from "@/components/Modal"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { ToggleButton } from "@/components/ToggleButton"
import { OrgContext } from "@/contexts"
import { LoginWidget } from "@/widgets/Login"
import { IconSearch } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { useContext } from "react"


export const Header = observer(() => {
  const orgCtx = useContext(OrgContext)!
    return (
        <div style={{height: '40px'}} className="flex-shrink-0 px-6">
            <SplitGroup>
              <span className='text-2xl font-bold underline'>StepWise</span>
              <div className="flex gap-4 items-center shrink">
                <ToggleButton isQuiet isSelected isDisabled>Runbooks</ToggleButton>
                <ToggleButton isQuiet isDisabled>Activity</ToggleButton>
                <ToggleButton isQuiet isDisabled>Vault</ToggleButton>
                <ToggleButton isQuiet isDisabled>Integrations</ToggleButton>
                <ToggleButton isQuiet isDisabled>Settings</ToggleButton>
                <AriaTextField aria-label="Search" icon={IconSearch} placeholder="Search"/>
                <ModalTrigger label="Login">
                  {close =>
                    <div>
                      <LoginWidget onLogin={() => {console.log('Submit'); close();}} />
                    </div>
                  }
                </ModalTrigger>
              </div>
            </SplitGroup>
        </div>
    )
})