import React, { ButtonHTMLAttributes, useRef } from 'react';
import { useEffect } from 'react';
import {useButton, AriaButtonProps, useFocusRing, useDrag, mergeProps} from 'react-aria';

import clsx from 'clsx'
import { ButtonProps } from './Props';

const Styles = {
    outline: 'outline-none focus:outline-none',
    border: 'border border-gray-800 dark:border-gray-600 hover:bg-gray-900',
    size: {
      xs: 'text-xs px-1 py-0.2',
      sm: 'text-xs px-3 py-0.5',
      md: 'text-sm px-3 py-1',
      lg: 'text-base px-3 py-1',
    },
    main: 'text-gray-900 hover:text-white font-medium rounded text-center dark:text-gray-400 dark:hover:text-white dark:hover:bg-gray-600 ',
    focus: 'focus:ring-gray-300 dark:focus:ring-gray-800 focus:ring-4',
    variant: {
      primary: '',
      secondary: '',
      icon: 'border-transparent',
      link: 'border-none !p-0 hover:underline hover:!text-black hover:!bg-white'
    },
}

/**
 * Primary UI component for user interaction
 */
export const Button = ({
  primary = false,
  elementType = 'button',
  size = 'md',
  variant = 'secondary',
  backgroundColor,
  label,
  children,
  ...props
}: ButtonProps) => {

  let ref = useRef(null)
  let { buttonProps } = useButton(props, ref)
  let { isFocusVisible, focusProps } = useFocusRing()

  return (
    <button
    //   type="button"
      className={
        clsx(
            ...[Styles.outline, Styles.border, Styles.main],
            Styles.size[size],
            Styles.variant[variant],
            isFocusVisible && Styles.focus
            )}
      style={{ backgroundColor }}
      {...props}
      {...mergeProps(buttonProps, focusProps)}
      ref={ref}
    >
      {label || children}
    </button>
  );
};
