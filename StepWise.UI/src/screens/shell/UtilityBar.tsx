import { SwButton } from "@/components/Button"
import { Icon } from "@/components/Icon"
import { SwPopover } from "@/components/Popover/Popover"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { useUtilityBar, UtilityActionItem, UtilityWidgetItem } from "@/stores/UtilityBar"
import { IconDots } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { Dialog, DialogTrigger } from "react-aria-components"


export const UtilityBar = observer(() => {
    return (
        <div className='bg-utility-surface bg-gradient-to-r from-utility-tint-start via-utility-tint-middle to-utility-tint-end'>
            <div className="h-[1px] w-full bg-gradient-to-r from-utility-gradient-start via-utility-gradient-middle to-utility-gradient-end">
            </div>
            <div className="px-3" style={{ height: '24px', flexGrow: 0, flexShrink: 0, display: 'flex', alignItems: 'center'}}>
                <SplitGroup>
                    <div className="flex items-center gap-2">
                        <BarGroup group="left"/>
                    </div>
                    <div className="flex items-center gap-2">
                        <BarGroup group="right"/>
                    </div>
                </SplitGroup>
            </div>
        </div>
    )
})


const BarGroup = observer(({group}: {group: string}) => {
    const utilityBar = useUtilityBar()

    return <>
        {utilityBar.groupItems(group).map(item =>
        'action' in item ?
        <UtilityBarAction key={item.id} item={item} /> :
        'widget' in item ?
        <UtilityBarWidget key={item.id} item={item} /> : <></>)}
    </>
})

const UtilityBarAction = observer( ({item}: {item: UtilityActionItem}) => <>
    <SwButton variant="link" size="xs" onPress={item.action} aria-label={item.label}
        aria-expanded={item['aria-expanded']} aria-controls={item['aria-controls']}>
        {item.icon ? <Icon icon={item.icon} size='16px' className='text-content stroke-current stroke-2' /> : item.label}
    </SwButton>
</>)

const UtilityBarWidget = observer( ({item}: {item: UtilityWidgetItem}) => <>
    <DialogTrigger>
    <SwButton variant="link" size="xs" >
        <Icon icon={item.icon || IconDots} size='16px' className='text-content stroke-current stroke-2' strokeWidth='0.1em' />
    </SwButton>
    <SwPopover>
        <Dialog>
            {item.widget}
        </Dialog>
    </SwPopover>
    </DialogTrigger>
</>)
