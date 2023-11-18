import clsx from 'clsx'

interface LogoIconProps {
  size?: 'xs' | 'sm' | 'md' | 'lg' | 'xl' | 'xxl' | 'xxxl'
}
const BaseLogoIconStyles = {
  size: {
    xs: 'w-8 h-8',
    sm: 'w-10 h-10',
    md: 'w-12 h-12',
    lg: 'w-16 h-16',
    xl: 'w-24 h-24',
    xxl: 'w-32 h-32',
    xxxl: 'w-48 h-48',
  }
}

export const LogoIcon = (props: LogoIconProps) => {
  const {
    size = 'xs',
} = props
  return (
    <svg className={
      clsx( 
        ' inline-block',
        BaseLogoIconStyles.size[size] 
      )
    } viewBox="0 0 99 99" fill="none" xmlns="http://www.w3.org/2000/svg">
      <mask id="mask0_1492_22548" style={{maskType: 'alpha'}} maskUnits="userSpaceOnUse" x="0" y="0" width="99" height="99">
      <rect width="99" height="99" rx="13" transform="matrix(1 0 0 -1 0 99)" fill="url(#paint0_linear_1492_22548)"/>
      </mask>
      <g mask="url(#mask0_1492_22548)">
      <path d="M0 78.2297C0 89.6986 9.29743 98.9961 20.7664 98.9961H78.2336C89.7026 98.9961 99 89.6987 99 78.2297V20.7625C99 9.29353 89.7026 -0.00390625 78.2336 -0.00390625H20.7664C9.29744 -0.00390625 0 9.29353 0 20.7625L0 78.2297Z" fill="#6100FF"/>
      <path d="M-34.7158 110.365L43.2336 35.5837C48.6489 30.3885 44.9903 21.2425 37.486 21.2155L-56.084 20.8784M-12.0532 122.464L61.6055 55.8497C67.2607 50.7354 63.6612 41.3404 56.0364 41.3141L-41.4209 40.9771M17.0113 128.184L74.6848 75.9706C80.3365 70.854 76.734 61.4623 69.1103 61.4379L-37.9547 61.0954" stroke="#fff" stroke-width="11"/>
      </g>
      <defs>
      <linearGradient id="paint0_linear_1492_22548" x1="73.946" y1="0.449272" x2="-0.333834" y2="99.489" gradientUnits="userSpaceOnUse">
      <stop stop-color="#E14646"/>
      <stop offset="1" stop-color="#C42626"/>
      </linearGradient>
      </defs>
    </svg>
  )
};