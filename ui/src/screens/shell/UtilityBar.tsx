import { IconBell } from "@tabler/icons-react";


export const UtilityBar = () => (
    <div
        className='bg-gray-100 border-gray-400'
        style={{borderTopWidth: '0.1em', flexBasis: '24px', flexGrow: 0, flexShrink: 0, display: 'flex', alignItems: 'center'}}
    >
        <IconBell size='16px' style={{marginLeft: 'auto'}} className='stroke-gray-800' strokeWidth='0.1em'/>
    </div>
)