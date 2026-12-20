import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';

export const appTheme = definePreset(Aura, {
  semantic: {
    primary: {
      50: '#eff8f5',
      100: '#d9eee6',
      200: '#b5ddce',
      300: '#85c4b0',
      400: '#52a38d',
      500: '#318570',
      600: '#216b5c',
      700: '#145249',
      800: '#123f39',
      900: '#10332f',
      950: '#071e1b',
    },
    colorScheme: {
      light: {
        primary: {
          color: '{primary.700}',
          inverseColor: '#ffffff',
          hoverColor: '{primary.800}',
          activeColor: '{primary.900}',
        },
      },
    },
  },
});
