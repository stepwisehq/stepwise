import tsParser from '@typescript-eslint/parser'
import tsPlugin from '@typescript-eslint/eslint-plugin'


export default [
    {
        files: ['src/**/*.ts', 'src/**/*.tsx', 'src/**/*.mts', 'src/**/*.cts'],
        ignores: ["src/client/**/*"],
        plugins: {
            typescript: tsPlugin,
        },
        languageOptions: {
            parser: tsParser,
        },
        rules: {
            semi: ["error", "never"],
            indent: ["error", 4, { ignoredNodes: ["ConditionalExpression", "JSXElement"] }]
        }
    }
];