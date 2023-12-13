const defaultTheme = require('tailwindcss/defaultTheme')

const round = (num) =>
  num
    .toFixed(7)
    .replace(/(\.[0-9]+?)0+$/, '$1')
    .replace(/\.0$/, '')
const em = (px, base) => `${round(px / base)}em`

/** @type {import('tailwindcss').Config} */
module.exports = {
  darkMode: 'class',
  content: [
    "./src/**/*.{js,ts,jsx,tsx}",
  ],
  theme: {
    extend: {
      fontFamily: {
        sans: ['Inter var', ...defaultTheme.fontFamily.sans],
      },
      typography: ({theme}) => ({
        /** Documentation optimized typography */
        doc: {
          css: [{
            '--tw-prose-bullets': theme('colors.slate[900]'),
            '--tw-prose-counters': theme('colors.slate[900]'),
            '--tw-prose-code-bg': theme('colors.slate[200]'),
            lineHeight: 1.25,
            h1: {
              marginTop: '1em',
              marginBottom: '0.4em',
              fontSize: em(32, 16),
              fontWeight: 700
            },
            h2: {
              marginTop: '1em',
              marginBottom: '0.7em'
            },
            p: {
              marginTop: 0,
              marginBottom: 0,
            },
            // "p + p": {
            //   marginTop: "1.5em"
            // },
            'ul, li': {
              marginTop: '0',
              marginBottom: '0'
            },

          },
          {
            '.prose :not(pre) code': {
              padding: '0.2em 0.4em',
              borderRadius: '6px',
              color: 'inherit',
              fontWeight: 'inherit',
              background: 'var(--tw-prose-code-bg)',
              fontSize: '85%'
            },
            'code::before': {
              content: '""',
            },
            'code::after': {
              content: '""',
            },
          },
          {
            '> :first-child': {
              marginTop: '0',
            },
            '> :last-child': {
              marginBottom: '0',
            },
          }],
        },
        /** Blog optimized typography */
        blog: {}
      }),
    },
  },
  plugins: [
    require('@tailwindcss/container-queries'),
    require('@tailwindcss/typography'),
    require('tailwindcss/plugin')(function ({addBase}) {
      addBase({
        '[type="search"]::-webkit-search-decoration': {display: 'none'},
        '[type="search"]::-webkit-search-cancel-button': {display: 'none'},
        '[type="search"]::-webkit-search-results-button': {display: 'none'},
        '[type="search"]::-webkit-search-results-decoration': {display: 'none'},
      })
    }),
  ],
}
