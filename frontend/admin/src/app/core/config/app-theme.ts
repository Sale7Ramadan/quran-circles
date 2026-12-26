import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';

export const appTheme = definePreset(Aura, {
  semantic: {
    primary: {
      50: '#f2f7ef',
      100: '#e4eedf',
      200: '#cadcc2',
      300: '#a6c39b',
      400: '#7aa570',
      500: '#59894f',
      600: '#3d6c3c',
      700: '#174c3c',
      800: '#123f32',
      900: '#0e3027',
      950: '#071d17',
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
