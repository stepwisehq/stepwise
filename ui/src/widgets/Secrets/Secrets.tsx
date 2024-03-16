import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwModal } from "@/components/Modal/Modal"
import { SwText } from "@/components/Text/Text"
import { SwInput } from "@/components/TextField/Input"
import { SwTextField } from "@/components/TextField/TextField"
import { useRootStore } from "@/hooks/useStores"
import { useSecretStore } from "@/stores/SecretStore"
import { IconPlus } from "@tabler/icons-react"
import { useMemo } from "react"
import { Dialog, DialogTrigger } from "react-aria-components"

export const Secrets = () => {
    const rootStore = useRootStore()
    const secrets = useSecretStore()

    useMemo(() => {
        secrets.list()
    }, [])

    rootStore.sw.secretListInOrg().then(s => console.log(s))
    return <>
        <div className="flex flex-col">
            <div>
                <CreateButton/>
            </div>
            <div>
                {secrets.secrets.map(s => <div>{s.name}</div>)}
            </div>
        </div>
    </>
}


export const CreateButton = () => {
    return <>
        <DialogTrigger>
                <SwButton>
                    <SwIcon icon={IconPlus}/>
                    <SwText>Add</SwText>
                </SwButton>
                <SwModal isDismissable>
                    <Dialog>
                        <div>
                            <SwTextField label="Name"/>
                            <SwTextField label="Value"/>
                            <div className="pt-2 flex flex-row-reverse">
                                <SwButton variant="cta">
                                    Create
                                </SwButton>
                            </div>
                        </div>
                    </Dialog>
                </SwModal>
        </DialogTrigger>
    </>
}