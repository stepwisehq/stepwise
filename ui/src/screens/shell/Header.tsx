import { Button } from "@/components/Button"
import { SearchField } from "@/components/Input/SearchField"
import { TextField } from "@/components/Input/TextField"
import { Link } from "@/components/Link"
import { ModalTrigger } from "@/components/Modal"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"


export const Header = () => {
    return (
        <div style={{height: '40px'}}>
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
                      <form onSubmit={() => {console.log('Submit'); close();}} style={{display: 'flex', flexDirection: 'column'}}>
                        <TextField label="Username"/>
                        <TextField label="Password" type="password"/>
                        <input id="last-name" />
                        <Button type="submit">
                          Login
                        </Button>
                      </form>
                    </div>
                  }
                </ModalTrigger>
              </div>
            </SplitGroup>
        </div>
    )
}