import { withThemeByClassName } from "@storybook/addon-themes";
import '../src/main.css'
import '../src/components/styles/global.css'
import { withStepWiseTheme } from "./ThemeDecorator";

export const parameters = {
  backgrounds: {
    default: 'light',
  },
  actions: { argTypesRegex: "^on[A-Z].*" },
  controls: {
    matchers: {
      color: /(background|color)$/i,
      date: /Date$/,
    },
  },
}

export const decorators = [
  withStepWiseTheme(),
  withThemeByClassName({
    themes: {
      light: "",
      dark: "dark",
    },
    defaultTheme: "light",
  }),
];