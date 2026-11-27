import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { projectsApi, type CreateProject, type ProjectArticle, type ProjectCatalogue } from './api';

const inlineErrors = { errorDisplay: 'inline' } as const;

export function catalogueKey(userId: string, organizationSlug: string) {
  return ['project-catalogue', userId, organizationSlug];
}

export function useProjectCatalogue(organizationSlug: string) {
  const { user } = useAccount();
  return useQuery({
    queryKey: catalogueKey(user.id, organizationSlug),
    queryFn: () => projectsApi.catalogue(organizationSlug),
    retry: false,
    meta: inlineErrors,
  });
}

export function useCreateCustomerAccount(organizationSlug: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  return useMutation({
    mutationFn: (name: string) => projectsApi.createCustomerAccount(organizationSlug, name),
    onSuccess: () =>
      client.invalidateQueries({ queryKey: catalogueKey(user.id, organizationSlug) }),
    meta: inlineErrors,
  });
}

export function useCreateProject(organizationSlug: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: CreateProject) => projectsApi.createProject(organizationSlug, body),
    onSuccess: () =>
      client.invalidateQueries({ queryKey: catalogueKey(user.id, organizationSlug) }),
    meta: inlineErrors,
  });
}

export function useRenameProject(organizationSlug: string, projectId: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: { name: string; expectedName: string }) =>
      projectsApi.renameProject(organizationSlug, projectId, body),
    onSuccess: () =>
      client.invalidateQueries({ queryKey: catalogueKey(user.id, organizationSlug) }),
    meta: inlineErrors,
  });
}

export function useSaveProjectArticle(
  organizationSlug: string,
  projectId: string,
  article?: ProjectArticle,
) {
  const { user } = useAccount();
  const client = useQueryClient();
  const queryKey = catalogueKey(user.id, organizationSlug);
  return useMutation({
    mutationFn: (name: string) =>
      article
        ? projectsApi.renameArticle(organizationSlug, projectId, article.id, {
            name,
            expectedName: article.name,
          })
        : projectsApi.addArticle(organizationSlug, projectId, { name }),
    onSuccess: async (saved) => {
      await client.cancelQueries({ queryKey });
      client.setQueryData<ProjectCatalogue>(
        queryKey,
        (catalogue) =>
          catalogue && {
            ...catalogue,
            projects: catalogue.projects.map((project) =>
              project.id === projectId
                ? {
                    ...project,
                    articles: [...project.articles.filter((item) => item.id !== saved.id), saved],
                  }
                : project,
            ),
          },
      );
      await client.invalidateQueries({ queryKey });
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409)
        return client.invalidateQueries({ queryKey });
    },
    meta: inlineErrors,
  });
}
