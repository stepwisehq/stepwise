import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwTagField } from "@/components/TagField/TagField"
import { IconX } from "@tabler/icons-react"
import { Item, ItemProps, Tag } from "react-aria-components"
import { useAsyncList } from "react-stately"


export function UserTagField() {
    const list = useAsyncList<{id: string, name: string, orgId: number}>({
        async load({filterText}) {
            // const results = await runbooks.search(orgCtx!.orgId!, filterText || "")

            const results = [{userName: 'foo@bar.com', orgId: 0}]

            const items = results.map(r => ({
                id: r.userName,
                name: r.userName,
                orgId: r.orgId
            }))
            return {items}
        }
    })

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