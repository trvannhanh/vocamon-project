import { MotionConfig } from 'framer-motion';
import { AppRouter } from './app/router';

function App() {
  return (
    <MotionConfig reducedMotion="user">
      <AppRouter />
    </MotionConfig>
  );
}

export default App;