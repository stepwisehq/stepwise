import { ErrorDto, KnownKeyValueType } from "@/client"
import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwModal } from "@/components/Modal/Modal"
import { SchemaForm, SubmitHandler } from "@/components/SchemaForm/SchemaForm"
import { SwTable } from "@/components/Table/Table"
import { SwText } from "@/components/Text/Text"
import { KeyValue, useKeyValueStore } from "@/stores/KeyValue"
import { RJSFSchema } from "@rjsf/utils"
import validator from '@rjsf/validator-ajv8'
import { IconPlus, IconTrash } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { useMemo, useState } from "react"
import { Cell, Column, Dialog, DialogTrigger, Row, TableBody, TableHeader } from "react-aria-components"


interface KeyValuesProps {
    label: string
    type: KnownKeyValueType
}

export const KeyValues = observer((props: KeyValuesProps) => {
    const secrets = useKeyValueStore()

    useMemo(async () => {
        await secrets.list()
    }, [])

    return <>
        <div className="flex flex-col">
            <div className="flex justify-between mb-2">
                <h2 className="text-4xl font-semibold">{props.label}</h2>
                <CreateButton type={props.type} />
            </div>
            <div>
                <SecretTable type={props.type} />
            </div>
        </div>
    </>
})

export const CreateButton = ({type}: {type: KnownKeyValueType}) => {
    return <>
        <DialogTrigger>
                <SwButton variant="cta">
                    <SwIcon icon={IconPlus}/>
                    <SwText>Create</SwText>
                </SwButton>
                <SwModal isDismissable>
                    <Dialog>
                        {({close}) => <CreateForm close={close} type={type}/> }
                    </Dialog>
                </SwModal>
        </DialogTrigger>
    </>
}

const CreateForm = ({close, type}: {close: Action, type: KnownKeyValueType}) => {
    const secrets = useKeyValueStore()
    const [swError, setSwError] = useState<ErrorDto | undefined>(undefined)
    const [formData, setFormData] = useState<any>({})

    const schema: RJSFSchema & any = {
        type: "object",
        "ui:submitButtonOptions": {
            "submitText": "Create"
        },
        required: ["name", "value"],
        properties: {
            name: { type: "string", title: "Name"},
            value: { type: "string", title: "Value", "ui:widget": "textarea"}
        }
    }

    const onSubmit = (close: Action): SubmitHandler => async ({formData}, event) => {
        console.log("Submit")
        event.preventDefault()
        try {
            await secrets.create(formData.name, formData.value, type).then(close)
        } catch(e) {
            const ex = e as ErrorDto
            setFormData(formData)
            setSwError(ex)
        }
    }

    return <div>
        <SchemaForm formData={formData} schema={schema} validator={validator} onSubmit={onSubmit(close)} swError={swError}>
            <div className="flex flex-row-reverse pt-2">
                <SwButton type="submit" variant="cta">
                    Create
                </SwButton>
            </div>
        </SchemaForm>
    </div>
}

const SecretTable = observer(({type}: {type: KnownKeyValueType}) => {
    const kv = useKeyValueStore()
    const items = kv.keyValues.filter(kv => kv.type == type).map(s => ({id: `${s.name}-${s.type}`, ...s}))
    return <>
        <SwTable>
            <TableHeader>
                <Column isRowHeader>Name</Column>
                <Column isRowHeader>Value</Column>
                <Column></Column>
            </TableHeader>
            <TableBody items={ items }>
                {(item) => <SecretRow secret={item} onDelete={() => kv.delete(item)} />}
            </TableBody>
        </SwTable>
    </>
})

const SecretRow = observer(({secret, onDelete}: {secret: KeyValue, onDelete: Action}) => <Row key = {secret.name}>
    <Cell><span className="font-mono">{secret.name}</span></Cell>
    <Cell><span className="font-mono">{secret.type == KnownKeyValueType.Secret ? "*****" : secret.value}</span></Cell>
    <Cell><div className="flex flex-row-reverse items-center"><SwButton onPress={onDelete} size="sm"><SwIcon icon={IconTrash}/></SwButton></div></Cell>
</Row>)