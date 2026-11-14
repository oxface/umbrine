import { createFileRoute } from '@tanstack/react-router';
import { HelpView } from '@/features/help/HelpView';

export const Route = createFileRoute('/$module/$article')({ component: Article });
function Article() {
  const { module, article } = Route.useParams();
  return <HelpView articleId={`${module}/${article}`} />;
}
