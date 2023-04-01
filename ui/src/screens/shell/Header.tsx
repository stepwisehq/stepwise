import { Button } from "@/components/Button"
import { SearchField } from "@/components/Input/SearchField"
import { TextField } from "@/components/Input/TextField"
import { Link } from "@/components/Link"
import { ModalTrigger } from "@/components/Modal"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { OrgContext } from "@/contexts"
import { LoginWidget } from "@/widgets/Login"
import { observer } from "mobx-react-lite"
import { useContext } from "react"


export const Header = observer(() => {
  const orgCtx = useContext(OrgContext)!
    return (
        <div style={{height: '40px'}} className="flex-shrink-0">
            <SplitGroup>
              <span className='text-2xl font-bold underline' style={{marginLeft: '30px'}}>StepWise</span>
              <div className="flex gap-4 mr-1 items-center shrink">
                <Button variant="link">Runbooks</Button>
                <Button variant="link">Activity</Button>
                <Button variant="link">Vault</Button>
                <Button variant="link">Integrations</Button>
                <Button variant="link">Settings</Button>
                <SearchField aria-label="Search" placeholder="Search" tight/>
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