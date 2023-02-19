import React, { ButtonHTMLAttributes, useRef } from 'react';
import { useEffect } from 'react';
import {useButton, AriaButtonProps, useFocusRing, useDrag} from 'react-aria';

import clsx from 'clsx'

const Styles = {
    outline: 'outline-none focus:outline-none',
    border: 'border border-gray-800 dark:border-gray-600 hover:bg-gray-900',
    size: {
      sm: 'text-xs px-3 py-0.5',
      md: 'text-sm px-3 py-1',
      lg: 'text-base px-3 py-1',
    },
    main: 'text-gray-900 hover:text-white font-medium rounded text-center dark:text-gray-400 dark:hover:text-white dark:hover:bg-gray-600 ',
    focus: 'focus:ring-gray-300 dark:focus:ring-gray-800 focus:ring-4'
}

interface ButtonProps extends React.PropsWithChildren<AriaButtonProps> {
  /**
   * Is this the principal call to action on the page?
   */
  primary?: boolean;

  /**
   * Button type
   */
  type?: ButtonHTMLAttributes<Element>['type']

  /**
   * What background color to use
   */
  backgroundColor?: string;
  /**
   * How large should the button be?
   */
  size?: 'sm' | 'md' | 'lg';
  /**
   * Button contents
   */
  label: string;
  /**
   * Optional click handler
   */
  onClick?: () => void;
}

/**
 * Primary UI component for user interaction
 */
export const Button = ({
  primary = false,
  size = 'md',
  backgroundColor,
  label,
  type = 'button',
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
            isFocusVisible && Styles.focus
            )}
      style={{ backgroundColor }}
      type={type}
      {...props}
      {...buttonProps}
      {...focusProps}
      ref={ref}
    >
      {label}
    </button>
  );
};
