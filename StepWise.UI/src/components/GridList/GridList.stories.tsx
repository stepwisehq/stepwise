import type { Meta, StoryObj } from '@storybook/react'

import { GridList, Item } from './GridList'
import { SwButton } from '../Button/Button'
import { Icon } from '../Icon'
import { IconDots, IconInfoCircle } from '@tabler/icons-react'
import { SwPopover } from '../Popover/Popover'
import { SwMenu, SwMenuItem, SwMenuTrigger } from '../Menu/Menu'
import { memo } from 'react'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Collections/GridList',
    component: GridList,
    tags: ['autodocs'],
} satisfies Meta<typeof GridList>

export default meta
type Story = StoryObj<typeof meta>


const GridItem = memo(Item)

export const Default = {
    render: () => (
        <GridList aria-label="Favorite pokemon" selectionMode="none" onAction={alert}>
            <GridItem textValue="Charizard" id="charizard">
                Charizard
                <SwButton isQuiet><Icon icon={IconInfoCircle}/></SwButton>
            </GridItem>
            <Item textValue="Charizard" id="squirtle">
                Squirtel
                <SwButton isQuiet><Icon icon={IconInfoCircle}/></SwButton>
            </Item>
            <Item textValue="Charizard" id="pikachu">
                Pikachu
                <SwMenuTrigger>
                    <SwButton isQuiet><Icon icon={IconDots}/></SwButton>
                    <SwPopover>
                        <SwMenu>
                            <SwMenuItem id="cut">Cut</SwMenuItem>
                            <SwMenuItem id="copy">Copy</SwMenuItem>
                            <SwMenuItem id="pate">Paste</SwMenuItem>
                        </SwMenu>
                    </SwPopover>
                </SwMenuTrigger>
            </Item>
        </GridList>
    )
}