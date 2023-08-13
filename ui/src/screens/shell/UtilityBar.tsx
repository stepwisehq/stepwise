import { AriaButton } from "@/components/AriaButton/AriaButton"
import { Icon } from "@/components/Icon"
import { Popover } from "@/components/Popover/Popover"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { UserPreference, useThemeCtx } from "@/stores/Theme"
import { useUtilityBar, UtilityActionItem, UtilityWidgetItem } from "@/stores/UtilityBar"
import { IconBell, IconDots, IconSelector } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { DialogTrigger } from "react-aria-components"


export const UtilityBar = observer(() => {
    const utilityBar = useUtilityBar()
    const theme = useThemeCtx()

    return (
        <div className='bg-white dark:bg-zinc-900'>
            <div className="h-[1px] w-full bg-gradient-to-r from-indigo-500 via-purple-500 to-pink-500">
            </div>
            <div className="px-3" style={{ flexBasis: '24px', flexGrow: 0, flexShrink: 0, display: 'flex', alignItems: 'center'}}>
                <SplitGroup>
                    <div className="flex items-center">
                        <BarGroup group="left"/>
                    </div>
                    <div className="flex items-center">
                        <AriaButton variant="link" size="xs" onPress={() => theme.setUserPreference(UserPreference.dark)} >
                            <IconBell size='16px' className='stroke-gray-800 dark:stroke-zinc-100' strokeWidth='0.1em'/>
                        </AriaButton>
                    </div>
                </SplitGroup>
            </div>
        </div>
    )
})


const BarGroup = observer(({group}: {group: string}) => {
    const utilityBar = useUtilityBar()

    return <>
        {utilityBar.groupItems(group).map((item) =>
        'action' in item ?
        <UtilityBarAction item={item} /> :
        'widget' in item ?
        <UtilityBarWidget item={item} /> : <></>)}
    </>
})

const UtilityBarAction = observer( ({item}: {item: UtilityActionItem}) => <>
    <AriaButton variant="link" size="xs" onPress={item.action} >
        <IconBell size='16px' className='stroke-gray-800 dark:stroke-zinc-100' strokeWidth='0.1em'/>
    </AriaButton>
</>)

const UtilityBarWidget = observer( ({item}: {item: UtilityWidgetItem}) => <>
    <DialogTrigger>
    <AriaButton variant="link" size="xs" >
        {/* <IconBell size='16px' className='stroke-gray-800 dark:stroke-zinc-100' strokeWidth='0.1em'/> */}
        <Icon icon={item.icon || IconDots} size='16px' className='stroke-gray-800 dark:stroke-zinc-100' strokeWidth='0.1em' />
    </AriaButton>
    <Popover>
        {item.widget}
    </Popover>
    </DialogTrigger>
</>)