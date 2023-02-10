import { createStyles, Text } from '@mantine/core';
import { useListState } from '@mantine/hooks';
import { DragDropContext, Droppable, Draggable } from 'react-beautiful-dnd';
import { IconGripVertical } from '@tabler/icons';
import { observer } from 'mobx-react-lite';
import { Runbook } from '../stores/Runbook.js';

const useStyles = createStyles((theme) => ({
  item: {
    display: 'flex',
    alignItems: 'center',
    borderRadius: theme.radius.md,
    border: `1px solid ${
      theme.colorScheme === 'dark' ? theme.colors.dark[5] : theme.colors.gray[2]
    }`,
    padding: `${theme.spacing.sm}px ${theme.spacing.xl}px`,
    paddingLeft: theme.spacing.xl - theme.spacing.md, // to offset drag handle
    backgroundColor: theme.colorScheme === 'dark' ? theme.colors.dark[5] : theme.white,
    marginBottom: theme.spacing.sm,
  },

  itemSelected: {
    borderColor: 'blue'
  },

  itemDragging: {
    boxShadow: theme.shadows.sm,
  },

  symbol: {
    fontSize: 30,
    fontWeight: 700,
    width: 60,
  },

  dragHandle: {
    ...theme.fn.focusStyles(),
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    height: '100%',
    color: theme.colorScheme === 'dark' ? theme.colors.dark[1] : theme.colors.gray[6],
    paddingLeft: theme.spacing.md,
    paddingRight: theme.spacing.md,
  },
}));

interface DndListHandleProps {
  data: {
    position: number;
    mass: number;
    symbol: string;
    name: string;
  }[];
}

const defaultData = [
    {position: 1, mass: 1, symbol: 'SN', name: 'Notify users'},
    {position: 1, mass: 1, symbol: 'DD', name: 'Pause alerts'},
]

const DndListHandle = observer(({runbook}: {runbook: Runbook}) => {
  const { classes, cx } = useStyles();
  const [state, handlers] = useListState(defaultData);

  console.log(runbook)

  // const items = runbook.steps.map((item, index) => (
  //   <Draggable key={item.symbol} index={index} draggableId={item.symbol}>
  //     {(provided, snapshot) => (
  //       <div
  //         onClick={() => item.selected = !item.selected}
  //         className={cx(classes.item, {
  //           [classes.itemDragging]: snapshot.isDragging,
  //           [classes.itemSelected]: item.selected
  //         })}
  //         ref={provided.innerRef}
  //         {...provided.draggableProps}
  //       >
  //         <div {...provided.dragHandleProps} className={classes.dragHandle}>
  //           <IconGripVertical size={18} stroke={1.5} />
  //         </div>
  //         <Text className={classes.symbol}>{item.symbol}</Text>
  //         <div>
  //           <Text>{item.label}</Text>
  //           <Text color="dimmed" size="sm">
  //             Inputs: 5 • Outputs: 2
  //           </Text>
  //         </div>
  //       </div>
  //     )}
  //   </Draggable>
  // ));

  return (
    <DragDropContext
      onDragEnd={({ destination, source }) => {
        console.log(destination)
        handlers.reorder({ from: source.index, to: destination?.index || 0 })
      }}
    >
      <Droppable droppableId="dnd-list" direction="vertical">
        {(provided) => (
          <div {...provided.droppableProps} ref={provided.innerRef}>
            {/* {items} */}
            {provided.placeholder}
          </div>
        )}
      </Droppable>
    </DragDropContext>
  );
})

export default DndListHandle