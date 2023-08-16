import type { Meta, StoryObj } from '@storybook/react'

import { GridList, Item } from './GridList'
import { Button } from '../Button/Button'
import { Icon } from '../Icon'
import { IconDots, IconInfoCircle } from '@tabler/icons-react'
import { Popover } from '../Popover/Popover'
import { Menu, MenuItem, MenuTrigger } from '../Menu/Menu'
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
                <Button isQuiet><Icon icon={IconInfoCircle}/></Button>
            </GridItem>
            <Item textValue="Charizard" id="squirtle">
                Squirtel
                <Button isQuiet><Icon icon={IconInfoCircle}/></Button>
            </Item>
            <Item textValue="Charizard" id="pikachu">
                Pikachu
                <MenuTrigger>
                    <Button isQuiet><Icon icon={IconDots}/></Button>
                    <Popover>
                        <Menu>
                            <MenuItem id="cut">Cut</MenuItem>
                            <MenuItem id="copy">Copy</MenuItem>
                            <MenuItem id="pate">Paste</MenuItem>
                        </Menu>
                    </Popover>
                </MenuTrigger>
            </Item>
        </GridList>
    )
}