import { IconBell } from "@tabler/icons-react";


export const UtilityBar = () => (
    <div
        className='bg-white dark:bg-zinc-900'
    >
        <div className="h-[1px] w-full bg-gradient-to-r from-indigo-500 via-purple-500 to-pink-500">
        </div>
        <div className="py-1 px-3" style={{ flexBasis: '24px', flexGrow: 0, flexShrink: 0, display: 'flex', alignItems: 'center'}}>
            <IconBell size='16px' style={{marginLeft: 'auto'}} className='stroke-gray-800 dark:stroke-zinc-100' strokeWidth='0.1em'/>
        </div>
       
    </div>
)