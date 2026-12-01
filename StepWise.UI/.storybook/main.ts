import type { StorybookConfig } from '@storybook/react-vite';
import { createServerProxy } from '../vite.config.ts';

const config: StorybookConfig = {
  "stories": [
    "../src/**/*.mdx",
    "../src/**/*.stories.@(js|jsx|ts|tsx)"
  ],
  "addons": [
    "@storybook/addon-links",
    "@storybook/addon-docs",
    {
      name: "@storybook/addon-themes",
      options: {
        postCss: true,
      },
    }
  ],
  "framework": {
    "name": "@storybook/react-vite",
    "options": {}
  },
  viteFinal: async (config) => {
    config.server = {...config.server, proxy: createServerProxy()};
    return config;
  },
  typescript: {
    check: false,
    reactDocgen: 'react-docgen-typescript',
    reactDocgenTypescriptOptions: {
      shouldExtractLiteralValuesFromEnum: true,
      shouldRemoveUndefinedFromOptional: true,
      propFilter: (prop: any) => {
        const isAriaProp = /(react-aria)|(react-types)/.test(prop.parent?.fileName)
        const isNodeModule = /node_modules/.test(prop.parent?.fileName)
        return prop.parent ? !isNodeModule || isAriaProp : true
      },
      // NOTE: this default cannot be changed
      savePropValueAsString: true,
    },
  }
};
export default config;
