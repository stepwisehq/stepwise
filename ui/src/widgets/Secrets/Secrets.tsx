import { useRootStore } from "@/hooks/useStores"

export const Secrets = () => {
    const rootStore = useRootStore()
    rootStore.sw.secretListInOrg().then(s => console.log(s))
    return <div>Foo</div>
}