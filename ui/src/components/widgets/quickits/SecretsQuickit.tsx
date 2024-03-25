import { KnownKeyValueType } from "@/client"
import { KeyValues } from "@/widgets/Secrets/Secrets"

export const SecretsQuickit = () => (
    <div className="p-2 min-w-[340px] flex flex-col gap-4">
        <KeyValues label="Variables" type={KnownKeyValueType.Variable} />
        <KeyValues label="Secrets" type={KnownKeyValueType.Secret} />
    </div>
)