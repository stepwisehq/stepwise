import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwTagField } from "@/components/TagField/TagField"
import { OrgContext } from "@/contexts"
import { useUserCtx } from "@/stores/UserStore"
import { IconX } from "@tabler/icons-react"
import { useContext } from "react"
import { Item, ItemProps, Tag } from "react-aria-components"
import { ListData, useAsyncList } from "react-stately"


export type UserData = {id: string, name: string, orgId: number}

export function UserTagField() {
    const orgCtx = useContext(OrgContext)
    const users = useUserCtx()

    const list = useAsyncList<UserData>({
        async load({filterText}) {
            const results = await users.search(orgCtx!.orgId!, filterText || "")

            const items = results.map(r => ({
                id: r.userName,
                name: r.userName,
                orgId: r.orgId
            }))
            return {items}
        }
    })

    return <>
        <UserTagFieldView list={list}/>
    </>
}

export function UserTagFieldView({list}: {list: ListData<UserData>}) {
    return <>
        <SwTagField items={list} onInputChange={value => list.setFilterText(value)}>
            {items => <Tag className={({isDisabled}) => `${isDisabled && 'text'}`}>
                <div className='flex items-center border rounded-full pl-2 pr-1'>
                    {items.name}
                    <SwButton size="xs" variant='icon' slot="remove"><SwIcon icon={IconX}/></SwButton>
                </div>
            </Tag>}
            {item => <SearchItem id={item.id} className={({isDisabled}) => `${isDisabled && 'text-slate-300'}`}>
                {({isDisabled}) => <div className={`${isDisabled && 'text-slate-300'}`}>{item.name}</div>}
            </SearchItem>}
        </SwTagField>
    </>
}

function SearchItem(props: ItemProps) {
    return (
    <Item
        {...props}
        className={({ isFocused, isSelected }) =>
            `my-item ${isFocused ? 'focused' : ''} ${isSelected ? 'selected' : ''}`}
    />
    )
}