import { ToggleButtonProps as AriaToggleButtonProps } from 'react-aria-components'


export interface ToggleButtonProps extends AriaToggleButtonProps {
    /**
   * Is this the principal call to action on the page?
   */
    isQuiet?: boolean

    variant?: 'cta' | 'primary' | 'secondary' | 'negative' | 'link' | 'icon'

    appearance?: 'fill' | 'outline'

    /**
   * How large should the button be?
   */
    size?: 'xs' | 'sm' | 'md' | 'lg'

}
