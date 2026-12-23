// The question forms whose fakes are TopicFake objects (specs/077). A new topic adds its line here.
import { circleArea } from "./circleAreaFake";
import type { TopicFake } from "./topicFake";

export const TOPICS: TopicFake[] = [circleArea];

export const topicOf = (form: string | undefined) => TOPICS.find((topic) => topic.form === form);
