import { defineConfig } from 'vite'

// Keep the two engine modules cacheable separately from the game and HUD.
export default defineConfig({
  build: {
    rolldownOptions: {
      output: {
        codeSplitting: {
          groups: [
            { name: 'three-core', test: /three[\\/]build[\\/]three\.core\.js/ },
            { name: 'three-renderer', test: /three[\\/]build[\\/]three\.module\.js/ },
            { name: 'react', test: /node_modules[\\/](react-dom|react|scheduler)[\\/]/ },
          ],
        },
      },
    },
  },
})
