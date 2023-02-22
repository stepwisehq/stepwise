import React from "react"
import { useLink } from "react-aria"

export function Link(props: any) {
    let ref = React.useRef(null);
    let { linkProps, isPressed } = useLink(
      { ...props, elementType: 'span' },
      ref
    );

    return (
      <span
        {...linkProps}
        ref={ref}
        style={{
          color: isPressed
            ? 'var(--blue)'
            : 'var(--spectrum-global-color-blue-700)',
          textDecoration: 'underline',
          cursor: 'pointer'
        }}
      >
        {props.children}
      </span>
    );
  }
  